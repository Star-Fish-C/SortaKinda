using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.Agent;
using Dalamud.Game.Agent.AgentArgTypes;
using Dalamud.Game.Inventory;
using Dalamud.Game.Inventory.InventoryEventArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using SortaKinda.Core;
using SortaKinda.Extensions;
using AgentId = Dalamud.Game.Agent.AgentId;

namespace SortaKinda.Classes;

public class SortingController : IDisposable
{
    private readonly SortRequestCoalescer requests = new();
    private readonly CancellationTokenSource shutdown = new();
    private bool applyingNativeChanges;
    private long suppressInventoryEventsUntil;
    private int sessionGeneration;

    public SortingController()
    {
        IGameInventory.Get().InventoryChanged += InventoryChanged;
        IClientState.Get().ClassJobChanged += JobChanged;
        IClientState.Get().TerritoryChanged += TerritoryChanged;
        IAgentLifecycle.Get().RegisterListener(AgentEvent.PreReceiveEvent, AgentId.InventoryContext, OnContextMenuEvent);
    }

    public void Dispose()
    {
        shutdown.Cancel();
        requests.Dispose();
        IGameInventory.Get().InventoryChanged -= InventoryChanged;
        IClientState.Get().ClassJobChanged -= JobChanged;
        IClientState.Get().TerritoryChanged -= TerritoryChanged;
        IAgentLifecycle.Get().UnregisterListener(OnContextMenuEvent);
    }

    public void OnLogin()
    {
        Interlocked.Increment(ref sessionGeneration);
        if (System.SystemConfiguration.SortOnLogin) LaunchSortTask();
    }

    public void OnLogout()
    {
        Interlocked.Increment(ref sessionGeneration);
    }

    private void JobChanged(uint classJobId)
    {
        if (System.SystemConfiguration.SortOnJobChange) LaunchSortTask();
    }

    private void TerritoryChanged(uint territoryId)
    {
        if (System.SystemConfiguration.SortOnZoneChange) LaunchSortTask();
    }

    private void InventoryChanged(IReadOnlyCollection<InventoryEventArgs> events)
    {
        // Native swaps can publish InventoryChanged after TryApply has returned.
        // Ignore that delayed echo, otherwise automatic sorting recursively starts
        // another pass for every swap and can grow memory without bound.
        if (applyingNativeChanges || Environment.TickCount64 < Volatile.Read(ref suppressInventoryEventsUntil)) return;
        var config = System.SystemConfiguration;
        var shouldTrigger = events.Any(inventoryEvent => inventoryEvent.Type switch
        {
            GameInventoryEvent.Added => config.SortOnItemAdded,
            GameInventoryEvent.Removed => config.SortOnItemRemoved,
            GameInventoryEvent.Changed => config.SortOnItemChanged,
            GameInventoryEvent.Moved => config.SortOnItemMoved,
            GameInventoryEvent.Split => config.SortOnItemSplit,
            GameInventoryEvent.Merged => config.SortOnItemMerged,
            _ => false,
        });
        if (!shouldTrigger) return;

        // TryRequest marks one pending pass while a sort is already running.
        LaunchSortTask();
    }

    private unsafe void OnContextMenuEvent(AgentEvent type, AgentArgs args)
    {
        if (!System.SystemConfiguration.EnableNativeSortOverride) return;
        if (System.CharacterConfiguration is not { } characterConfiguration) return;
        if (args is not AgentReceiveEventArgs receiveEventArgs) return;
        if (receiveEventArgs.EventKind is not (71 or 72)) return;
        if (receiveEventArgs.ValueCount < 2) return;
        if (!receiveEventArgs.AtkValueEnumerable.ElementAt(1).TryGet(out int eventKind)) return;

        var agentContext = AgentInventoryContext.Instance();
        if (agentContext is null) return;
        var eventIndex = eventKind + 8;
        var eventIds = agentContext->EventIds;
        if (eventIndex < 0 || eventIndex >= eventIds.Length) return;
        if (eventIds[eventIndex] is not 40) return;

        var targetInventory = agentContext->TargetInventoryId.AdjustedInventoryType;
        var supported = characterConfiguration.Inventories.Values
            .Any(inventory => inventory.SlotSets.Any(set => set.InventoryType.AdjustedInventoryType == targetInventory));
        if (!supported) return;

        IPluginLog.Get().Information("Intercepted the native Sort command for a supported inventory.");
        LaunchSortTask();
        args.PreventOriginal();
        agentContext->Hide();
    }

    /// <summary>Coalesces requests; at most the active pass and one follow-up pass are retained.</summary>
    public void LaunchSortTask()
    {
        if (!requests.TryRequest())
        {
            IPluginLog.Get().Debug("Inventory sort request coalesced into the active pass.");
            return;
        }

        IPluginLog.Get().Information("Inventory sort requested.");
        _ = IFramework.Get().RunOnFrameworkThread(RunScheduledSort);
    }

    private async void RunScheduledSort()
    {
        if (requests.IsDisposed || shutdown.IsCancellationRequested) return;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var generation = Volatile.Read(ref sessionGeneration);
            for (var attempt = 0; attempt < 3 && !shutdown.IsCancellationRequested; attempt++)
            {
                var inputs = await IFramework.Get().RunOnFrameworkThread(() =>
                    System.CharacterConfiguration is { } character
                        ? ManagedSortAdapter.CaptureInputs(character, System.SystemConfiguration)
                        : []
                ).ConfigureAwait(false);

                var results = await Task.Run(
                    () => inputs.Select(input => new InventorySortResult(
                        input.InventoryType,
                        InventorySortPlanner.Build(input.Slots, input.Rules, input.UnassignedComparison)
                    )).ToArray(),
                    shutdown.Token
                ).ConfigureAwait(false);

                IPluginLog.Get().Information($"Inventory sort plan built: {results.Sum(result => result.Plan.Swaps.Count)} swap(s) across {results.Length} inventory group(s).");

                var applied = await IFramework.Get().RunOnFrameworkThread(() => TryApply(results, generation)).ConfigureAwait(false);
                if (applied) break;

                IPluginLog.Get().Warning($"Inventory changed before the sort plan could be applied; recalculating ({attempt + 1}/2).");
            }
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
            // Normal during logout/plugin disposal.
        }
        catch (Exception exception)
        {
            IPluginLog.Get().Error(exception, "Exception while planning or applying an inventory sort.");
        }
        finally
        {
            stopwatch.Stop();
            if (System.SystemConfiguration.EnableSortLogging)
            {
                IPluginLog.Get().Information($"Sorting pass completed in {stopwatch.Elapsed.TotalMilliseconds:F2} ms.");
            }

            if (requests.Complete() && !shutdown.IsCancellationRequested)
            {
                _ = IFramework.Get().RunOnFrameworkThread(RunScheduledSort);
            }
        }
    }

    private unsafe bool TryApply(IReadOnlyList<InventorySortResult> results, int generation)
    {
        if (shutdown.IsCancellationRequested || !IClientState.Get().IsLoggedIn || generation != Volatile.Read(ref sessionGeneration)) return true;

        if (results.Count == 0)
        {
            IPluginLog.Get().Warning("Inventory sort requested, but no configured inventory layout was captured.");
            return true;
        }

        foreach (var result in results.Where(result => result.Plan.IsValid))
        {
            var current = ManagedSortAdapter.CaptureForValidation(result.InventoryType, result.Plan.OriginalSlots);
            if (!InventorySortPlanner.MatchesSnapshot(result.Plan.OriginalSlots, current)) return false;
            if (result.Plan.Swaps.Any(swap =>
                    result.InventoryType.GetItemOrderData(swap.LeftPosition) is null
                    || result.InventoryType.GetItemOrderData(swap.RightPosition) is null))
            {
                IPluginLog.Get().Warning($"Skipped {result.InventoryType.AdjustedName}: an ItemOrder entry was unavailable.");
                return true;
            }
        }

        var changed = false;
        applyingNativeChanges = true;
        try
        {
            foreach (var result in results)
            {
                if (!result.Plan.IsValid)
                {
                    IPluginLog.Get().Warning($"Skipped {result.InventoryType.AdjustedName}: {result.Plan.Error}");
                    continue;
                }

                foreach (var swap in result.Plan.Swaps)
                {
                    var left = result.InventoryType.GetItemOrderData(swap.LeftPosition);
                    var right = result.InventoryType.GetItemOrderData(swap.RightPosition);
                    (*left, *right) = (*right, *left);
                    changed = true;
                }
            }

            if (changed)
            {
                Volatile.Write(ref suppressInventoryEventsUntil, Environment.TickCount64 + 1500);
                RaptureAtkModule.Instance()->AgentUpdateFlag |= RaptureAtkModule.AgentUpdateFlags.InventoryUpdate;
                ItemOrderModule.Instance()->HasChanges = true;
                IPluginLog.Get().Information($"Applied inventory sort: {results.Sum(result => result.Plan.Swaps.Count)} native swap(s).");
            }
            else
            {
                IPluginLog.Get().Information("Inventory sort completed without changes.");
            }
        }
        finally
        {
            applyingNativeChanges = false;
        }

        return true;
    }
}

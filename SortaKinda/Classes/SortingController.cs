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
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using SortaKinda.Core;
using SortaKinda.Extensions;
using AgentId = Dalamud.Game.Agent.AgentId;

namespace SortaKinda.Classes;

public class SortingController : IDisposable
{
    public enum SortExecutionState
    {
        Idle,
        Queued,
        Capturing,
        Planning,
        Applying,
        Faulted,
        AutoSortSuspended,
    }

    private sealed record ExpectedNativeLayout(InventoryType InventoryType, IReadOnlyList<ItemSnapshot> Slots);
    private readonly record struct NativeSwap(nint Left, nint Right);

    private readonly SortRequestCoalescer requests = new();
    private readonly CancellationTokenSource shutdown = new();
    private readonly object sessionGate = new();
    private CancellationTokenSource sessionCancellation = new();
    private readonly List<ExpectedNativeLayout> expectedNativeLayouts = [];
    private bool applyingNativeChanges;
    private int sessionGeneration;
    private int autoTriggerFailures;
    private bool autoSortSuspended;

    public SortExecutionState State { get; private set; } = SortExecutionState.Idle;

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
        lock (sessionGate)
        {
            sessionCancellation.Cancel();
            sessionCancellation.Dispose();
        }
        requests.Dispose();
        IGameInventory.Get().InventoryChanged -= InventoryChanged;
        IClientState.Get().ClassJobChanged -= JobChanged;
        IClientState.Get().TerritoryChanged -= TerritoryChanged;
        IAgentLifecycle.Get().UnregisterListener(OnContextMenuEvent);
    }

    public void OnLogin()
    {
        ResetSessionCancellation();
        autoTriggerFailures = 0;
        autoSortSuspended = false;
        State = SortExecutionState.Idle;
        Interlocked.Increment(ref sessionGeneration);
        if (System.SystemConfiguration.SortOnLogin) LaunchSortTask();
    }

    public void OnLogout()
    {
        Interlocked.Increment(ref sessionGeneration);
        lock (sessionGate) sessionCancellation.Cancel();
        requests.CancelPending();
        expectedNativeLayouts.Clear();
        State = SortExecutionState.Idle;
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
        if (applyingNativeChanges || ConsumeExpectedNativeEvents()) return;
        if (autoSortSuspended) return;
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
        LaunchSortTask(isAutomatic: true);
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
    public void LaunchSortTask(bool isAutomatic = false)
    {
        if (isAutomatic && autoSortSuspended) return;
        if (!requests.TryRequest())
        {
            if (isAutomatic && ++autoTriggerFailures >= 100)
            {
                autoSortSuspended = true;
                State = SortExecutionState.AutoSortSuspended;
                IChatGui.Get().Print("SortaKinda: 自动整理已暂停，检测到异常连续触发。请使用 /sort 手动整理或重载插件。", "SortaKinda");
                IPluginLog.Get().Error("Automatic sorting suspended after 100 coalesced triggers.");
            }
            IPluginLog.Get().Debug("Inventory sort request coalesced into the active pass.");
            return;
        }

        IPluginLog.Get().Information("Inventory sort requested.");
        State = SortExecutionState.Queued;
        _ = IFramework.Get().RunOnTick(RunScheduledSort);
    }

    private async Task RunScheduledSort()
    {
        if (requests.IsDisposed || shutdown.IsCancellationRequested) return;
        var stopwatch = Stopwatch.StartNew();
        var token = GetSessionToken();

        try
        {
            var generation = Volatile.Read(ref sessionGeneration);
            for (var attempt = 0; attempt < 3 && !shutdown.IsCancellationRequested; attempt++)
            {
                token.ThrowIfCancellationRequested();
                State = SortExecutionState.Capturing;
                var inputs = await IFramework.Get().RunOnFrameworkThread(() =>
                    System.CharacterConfiguration is { } character
                        ? ManagedSortAdapter.CaptureInputs(character, System.SystemConfiguration)
                        : []
                ).ConfigureAwait(false);

                State = SortExecutionState.Planning;
                var results = await Task.Run(
                    () => inputs.Select(input => new InventorySortResult(
                        input.InventoryType,
                        InventorySortPlanner.Build(input.Slots, input.Rules, input.UnassignedComparison)
                    )).ToArray(),
                    token
                ).ConfigureAwait(false);

                IPluginLog.Get().Information($"Inventory sort plan built: {results.Sum(result => result.Plan.Swaps.Count)} swap(s) across {results.Length} inventory group(s).");

                State = SortExecutionState.Applying;
                var applied = await IFramework.Get().RunOnFrameworkThread(() => TryApply(results, generation)).ConfigureAwait(false);
                if (applied) break;

                IPluginLog.Get().Warning($"Inventory changed before the sort plan could be applied; recalculating ({attempt + 1}/2).");
            }
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
            // Normal during logout/plugin disposal.
        }
        catch (OperationCanceledException)
        {
            State = SortExecutionState.Idle;
        }
        catch (Exception exception)
        {
            State = SortExecutionState.Faulted;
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
                State = SortExecutionState.Queued;
                _ = IFramework.Get().RunOnTick(RunScheduledSort);
            }
            else if (!autoSortSuspended) State = SortExecutionState.Idle;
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

        if (results.Any(result => !result.Plan.IsValid))
        {
            foreach (var result in results.Where(result => !result.Plan.IsValid))
                IPluginLog.Get().Warning($"Aborted {result.InventoryType.AdjustedName}: {result.Plan.Error}");
            return true;
        }

        var nativeSwaps = new List<NativeSwap>();
        foreach (var result in results)
        {
            var current = ManagedSortAdapter.CaptureForValidation(result.InventoryType, result.Plan.OriginalSlots);
            if (!InventorySortPlanner.MatchesSnapshot(result.Plan.OriginalSlots, current)) return false;
            foreach (var swap in result.Plan.Swaps)
            {
                var left = result.InventoryType.GetItemOrderData(swap.LeftPosition);
                var right = result.InventoryType.GetItemOrderData(swap.RightPosition);
                if (left is null || right is null)
                {
                    IPluginLog.Get().Warning($"Aborted {result.InventoryType.AdjustedName}: an ItemOrder entry was unavailable.");
                    return false;
                }

                nativeSwaps.Add(new NativeSwap((nint)left, (nint)right));
            }
        }

        var changed = false;
        applyingNativeChanges = true;
        try
        {
            foreach (var nativeSwap in nativeSwaps)
            {
                var left = (ItemOrderModuleSorterItemEntry*)nativeSwap.Left;
                var right = (ItemOrderModuleSorterItemEntry*)nativeSwap.Right;
                (*left, *right) = (*right, *left);
                changed = true;
            }

            if (changed)
            {
                autoTriggerFailures = 0;
                expectedNativeLayouts.Clear();
                expectedNativeLayouts.AddRange(results
                    .Where(result => result.Plan.IsValid && result.Plan.Swaps.Count > 0)
                    .Select(result => new ExpectedNativeLayout(result.InventoryType, result.Plan.FinalSlots)));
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

    private CancellationToken GetSessionToken()
    {
        lock (sessionGate) return sessionCancellation.Token;
    }

    private void ResetSessionCancellation()
    {
        lock (sessionGate)
        {
            sessionCancellation.Cancel();
            sessionCancellation.Dispose();
            sessionCancellation = new CancellationTokenSource();
        }
    }

    private bool ConsumeExpectedNativeEvents()
    {
        if (expectedNativeLayouts.Count == 0) return false;

        var matched = expectedNativeLayouts.All(expected =>
        {
            var current = ManagedSortAdapter.CaptureForValidation(expected.InventoryType, expected.Slots);
            return InventorySortPlanner.MatchesItemLayout(expected.Slots, current);
        });
        if (!matched) return false;

        expectedNativeLayouts.Clear();
        return true;
    }
}

using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using KamiToolKit.Controllers;
using KamiToolKit.Enums;
using KamiToolKit.Nodes;

namespace SortaKinda.Classes;

/// <summary>
/// Adds SortaKinda's sort command to the three main inventory addons only.
/// </summary>
public unsafe sealed class NativeInventoryButtonController : IDisposable
{
    private readonly AddonController<AddonInventoryExpansion> inventory;
    private readonly AddonController<AddonInventoryExpansion> inventoryLarge;
    private readonly AddonController<AddonInventoryExpansion> inventoryExpansion;
    private readonly CancellationTokenSource shutdown = new();

    private CircleButtonNode? inventoryButton;
    private TextButtonNode? inventoryLargeButton;
    private TextButtonNode? inventoryExpansionButton;

    public NativeInventoryButtonController()
    {
        inventory = new AddonController<AddonInventoryExpansion>
        {
            AddonName = "Inventory",
            OnSetup = AttachInventory,
            OnFinalize = DetachInventory,
        };
        inventoryLarge = new AddonController<AddonInventoryExpansion>
        {
            AddonName = "InventoryLarge",
            OnSetup = AttachInventoryLarge,
            OnFinalize = DetachInventoryLarge,
        };
        inventoryExpansion = new AddonController<AddonInventoryExpansion>
        {
            AddonName = "InventoryExpansion",
            OnSetup = AttachInventoryExpansion,
            OnFinalize = DetachInventoryExpansion,
        };

        inventory.Enable();
        inventoryLarge.Enable();
        inventoryExpansion.Enable();
    }

    public void Dispose()
    {
        shutdown.Cancel();
        inventory.Dispose();
        inventoryLarge.Dispose();
        inventoryExpansion.Dispose();
    }

    private void AttachInventory(AddonInventoryExpansion* addon)
    {
        if (addon->RootNode is null || inventoryButton is not null) return;

        var armoryButton = addon->GetNodeById(17);
        var saddlebagButton = addon->GetNodeById(16);
        if (armoryButton is not null) armoryButton->SetXFloat(49f);
        if (saddlebagButton is not null) saddlebagButton->SetXFloat(49f);

        inventoryButton = new CircleButtonNode
        {
            Size = new Vector2(28f, 28f),
            Position = new Vector2(19f, 414f),
            Icon = CircleButtonIcon.Sort,
            IsVisible = true,
            TextTooltip = Loc.Text("Sort.All"),
        };
        AttachSortAction(inventoryButton);
        inventoryButton.AttachNode(addon->RootNode);
        IPluginLog.Get().Debug("Injected native SortaKinda button into Inventory.");
    }

    private void DetachInventory(AddonInventoryExpansion* addon)
    {
        var armoryButton = addon->GetNodeById(17);
        var saddlebagButton = addon->GetNodeById(16);
        if (armoryButton is not null) armoryButton->SetXFloat(33f);
        if (saddlebagButton is not null) saddlebagButton->SetXFloat(33f);
        inventoryButton?.Dispose();
        inventoryButton = null;
        IPluginLog.Get().Debug("Removed native SortaKinda button from Inventory.");
    }

    private void AttachInventoryLarge(AddonInventoryExpansion* addon)
    {
        if (addon->RootNode is null || inventoryLargeButton is not null) return;

        inventoryLargeButton = CreateTextButton(new Vector2(19f, 412f));
        AttachSortAction(inventoryLargeButton);
        inventoryLargeButton.AttachNode(addon->RootNode);
        IPluginLog.Get().Debug("Injected native SortaKinda button into InventoryLarge.");
    }

    private void DetachInventoryLarge(AddonInventoryExpansion* addon)
    {
        inventoryLargeButton?.Dispose();
        inventoryLargeButton = null;
        IPluginLog.Get().Debug("Removed native SortaKinda button from InventoryLarge.");
    }

    private void AttachInventoryExpansion(AddonInventoryExpansion* addon)
    {
        if (addon->RootNode is null || inventoryExpansionButton is not null) return;

        inventoryExpansionButton = CreateTextButton(new Vector2(19f, 742f));
        AttachSortAction(inventoryExpansionButton);
        inventoryExpansionButton.AttachNode(addon->RootNode);
        IPluginLog.Get().Debug("Injected native SortaKinda button into InventoryExpansion.");
    }

    private void DetachInventoryExpansion(AddonInventoryExpansion* addon)
    {
        inventoryExpansionButton?.Dispose();
        inventoryExpansionButton = null;
        IPluginLog.Get().Debug("Removed native SortaKinda button from InventoryExpansion.");
    }

    private static TextButtonNode CreateTextButton(Vector2 position)
        => new()
        {
            String = Loc.Text("Sort.All"),
            Size = new Vector2(100f, 28f),
            Position = position,
            TextTooltip = Loc.Text("Sort.All"),
            IsVisible = true,
        };

    private void AttachSortAction(ButtonBase button)
    {
        button.OnClick = () =>
        {
            System.SortingController.LaunchSortTask();
            button.HideTooltip();
            button.IsEnabled = false;
            _ = RestoreButtonAsync(button);
        };
    }

    private Task RestoreButtonAsync(ButtonBase button)
        => Task.Delay(TimeSpan.FromSeconds(5), shutdown.Token).ContinueWith(
            _ => IFramework.Get().RunOnTick(() =>
            {
                if (!shutdown.IsCancellationRequested && button.Node != null) button.IsEnabled = true;
            }, cancellationToken: shutdown.Token),
            shutdown.Token,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
}

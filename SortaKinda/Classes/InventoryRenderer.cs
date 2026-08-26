using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using SortaKinda.Configuration;
using SortaKinda.Extensions;
using SortaKinda.Localization;

namespace SortaKinda.Classes;

public static unsafe class InventoryRenderer
{
    private readonly record struct SlotKey(InventoryType Inventory, int Slot);
    private readonly record struct SlotChange(SlotKey Key, Guid OldRuleId, Guid NewRuleId);
    private sealed record AssignmentOperation(List<SlotChange> Changes);

    private static readonly List<AssignmentOperation> UndoHistory = [];
    private static readonly List<AssignmentOperation> RedoHistory = [];
    private static readonly HashSet<SlotKey> PreviewSlots = [];

    private static bool painting;
    private static bool clearing;
    private static Vector2 paintStart;
    private static Vector2 paintEnd;

    public static Guid SelectedRuleId { get; set; } = SlotSet.IgnoreSlotsId;

    public static bool IsPainting => painting;

    public static void ResetEditingSession()
    {
        TextureCache.Clear();
        painting = false;
        PreviewSlots.Clear();
        UndoHistory.Clear();
        RedoHistory.Clear();
        SelectedRuleId = SlotSet.IgnoreSlotsId;
    }

    public static void DrawMainInventoryQuad()
    {
        if (!CanDrawInventory()) return;
        BeginFrame();

        var spacing = 6f * ImGuiHelpers.GlobalScale;
        var available = ImGui.GetContentRegionAvail();
        var cellSize = Math.Clamp((available.X - spacing * 12f) / 10f, 24f * ImGuiHelpers.GlobalScale, 43f * ImGuiHelpers.GlobalScale);

        using var table = ImRaii.Table("MainInventoryQuad", 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoSavedSettings);
        if (table)
        {
            DrawTableCell(InventoryType.Inventory1, cellSize);
            DrawTableCell(InventoryType.Inventory2, cellSize);
            ImGui.TableNextRow();
            DrawTableCell(InventoryType.Inventory3, cellSize);
            DrawTableCell(InventoryType.Inventory4, cellSize);
        }

        EndFrame();
    }

    public static void DrawArmoryInventory(InventoryType inventory)
    {
        if (!CanDrawInventory()) return;
        BeginFrame();
        var available = ImGui.GetContentRegionAvail();
        var cellSize = Math.Clamp((available.X - 32f * ImGuiHelpers.GlobalScale) / 5f, 28f * ImGuiHelpers.GlobalScale, 48f * ImGuiHelpers.GlobalScale);
        DrawGrid(inventory, cellSize);
        EndFrame();
    }

    public static void SynchronizePriorities()
    {
        if (System.CharacterConfiguration is not { } characterConfiguration) return;
        foreach (var inventory in characterConfiguration.Inventories.Values)
        {
            foreach (var slotSet in inventory.SlotSets)
            {
                slotSet.Priority = Math.Max(0, System.SystemConfiguration.RuleSets.FindIndex(rule => rule.RuleSetId == slotSet.RuleSetId));
            }
        }
        characterConfiguration.Save();
    }

    private static bool CanDrawInventory()
    {
        if (System.CharacterConfiguration is not null && IClientState.Get().IsLoggedIn) return true;
        ImGui.TextDisabled(Loc.IsChinese ? "登录角色后才能编辑库存布局。" : "Log in to edit the inventory layout.");
        return false;
    }

    private static void DrawTableCell(InventoryType inventory, float cellSize)
    {
        ImGui.TableNextColumn();
        using var id = ImRaii.PushId(inventory.ToString());
        DrawGrid(inventory, cellSize);
    }

    private static void DrawGrid(InventoryType inventory, float cellSize)
    {
        var itemCount = inventory.ItemsPerPage;
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, ImGuiHelpers.ScaledVector2(5, 5));
        using var group = ImRaii.Group();

        for (var slot = 0; slot < itemCount; slot++)
        {
            if (slot % 5 != 0) ImGui.SameLine();
            DrawSlot(inventory, slot, cellSize);
        }
    }

    private static void DrawSlot(InventoryType inventory, int slot, float size)
    {
        using var id = ImRaii.PushId($"{inventory}:{slot}");
        var key = new SlotKey(inventory, slot);
        var item = inventory.GetItem(slot);
        var slotSize = new Vector2(size, size);

        // Always create a real ImGui button. Drawing an occupied slot with ImGui.Image
        // makes it look correct, but it does not provide reliable mouse capture and
        // prevents the selection gesture from behaving like the old inventory UI.
        ImGui.InvisibleButton("slot", slotSize);

        var rectMin = ImGui.GetItemRectMin();
        var rectMax = ImGui.GetItemRectMax();

        if (item is not null && item->ItemId != 0)
        {
            var texture = TextureCache.GetIcon(item->IconId).GetWrapOrEmpty();
            ImGui.GetWindowDrawList().AddImage(texture.Handle, rectMin, rectMax, Vector2.Zero, Vector2.One,
                ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.82f)));
        }

        if (ImGui.IsItemClicked(ImGuiMouseButton.Left)) StartPainting(false);
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) StartPainting(true);

        if (painting && RectanglesIntersect(rectMin, rectMax, SelectionMin, SelectionMax)) PreviewSlots.Add(key);

        var rule = GetRule(GetRuleId(key));
        var color = rule?.Color ?? KnownColor.White.Vector();
        if (PreviewSlots.Contains(key)) color = clearing ? KnownColor.White.Vector() : GetRule(SelectedRuleId)?.Color ?? KnownColor.White.Vector();
        if (ImGui.IsItemHovered()) color = Vector4.Lerp(color, Vector4.One, 0.35f);

        ImGui.GetWindowDrawList().AddRect(rectMin, rectMax, ImGui.GetColorU32(color), Math.Max(2f, size / 9f), ImDrawFlags.None,
            PreviewSlots.Contains(key) ? 3.2f : 2f);

        if (ImGui.IsItemHovered())
        {
            using var tooltip = ImRaii.Tooltip();
            if (item is not null && item->ItemId != 0) ImGui.TextUnformatted(item->Name);
            ImGui.TextColored(color, rule?.Name ?? Loc.Text("Rules.Unsorted"));
            ImGui.TextDisabled($"{inventory.Name} #{slot + 1}");
        }
    }

    private static Vector2 SelectionMin => new(Math.Min(paintStart.X, paintEnd.X), Math.Min(paintStart.Y, paintEnd.Y));
    private static Vector2 SelectionMax => new(Math.Max(paintStart.X, paintEnd.X), Math.Max(paintStart.Y, paintEnd.Y));

    private static void BeginFrame()
    {
        HandleHistoryShortcuts();
        PreviewSlots.Clear();
        if (painting) paintEnd = ImGui.GetMousePos();
    }

    private static void EndFrame()
    {
        if (!painting) return;

        var color = clearing ? KnownColor.White.Vector() : GetRule(SelectedRuleId)?.Color ?? KnownColor.White.Vector();
        ImGui.GetWindowDrawList().AddRect(SelectionMin, SelectionMax, ImGui.GetColorU32(color), 2f, ImDrawFlags.None, 2.5f);
        ImGui.GetWindowDrawList().AddRectFilled(SelectionMin, SelectionMax, ImGui.GetColorU32(color with { W = 0.15f }), 2f);

        if (ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            painting = false;
            PreviewSlots.Clear();
            return;
        }

        var button = clearing ? ImGuiMouseButton.Right : ImGuiMouseButton.Left;
        if (!ImGui.IsMouseReleased(button)) return;

        ApplyAssignment(PreviewSlots, clearing ? SlotSet.IgnoreSlotsId : SelectedRuleId);
        painting = false;
        PreviewSlots.Clear();
    }

    private static void StartPainting(bool clear)
    {
        painting = true;
        clearing = clear;
        paintStart = ImGui.GetMousePos();
        paintEnd = paintStart;
    }

    private static void HandleHistoryShortcuts()
    {
        var io = ImGui.GetIO();
        if (!io.KeyCtrl || io.WantTextInput) return;
        if (ImGui.IsKeyPressed(ImGuiKey.Z)) Undo();
        if (ImGui.IsKeyPressed(ImGuiKey.Y)) Redo();
    }

    private static void ApplyAssignment(IEnumerable<SlotKey> keys, Guid targetRuleId)
    {
        var changes = keys.Distinct()
            .Select(key => new SlotChange(key, GetRuleId(key), targetRuleId))
            .Where(change => change.OldRuleId != change.NewRuleId)
            .ToList();
        if (changes.Count == 0) return;

        ApplyChanges(changes, useOldValue: false);
        IPluginLog.Get().Information($"Assigned {changes.Count} inventory slot(s) to rule {targetRuleId}.");
        UndoHistory.Add(new AssignmentOperation(changes));
        if (UndoHistory.Count > 50) UndoHistory.RemoveAt(0);
        RedoHistory.Clear();
    }

    private static void Undo()
    {
        if (UndoHistory.Count == 0) return;
        var operation = UndoHistory[^1];
        UndoHistory.RemoveAt(UndoHistory.Count - 1);
        ApplyChanges(operation.Changes, useOldValue: true);
        RedoHistory.Add(operation);
    }

    private static void Redo()
    {
        if (RedoHistory.Count == 0) return;
        var operation = RedoHistory[^1];
        RedoHistory.RemoveAt(RedoHistory.Count - 1);
        ApplyChanges(operation.Changes, useOldValue: false);
        UndoHistory.Add(operation);
    }

    private static void ApplyChanges(IEnumerable<SlotChange> changes, bool useOldValue)
    {
        if (System.CharacterConfiguration is not { } characterConfiguration) return;
        foreach (var change in changes) SetRule(change.Key, useOldValue ? change.OldRuleId : change.NewRuleId);
        characterConfiguration.Save();
    }

    private static void SetRule(SlotKey key, Guid ruleId)
    {
        if (System.CharacterConfiguration is not { } characterConfiguration) return;
        if (!characterConfiguration.Inventories.TryGetValue(key.Inventory, out var inventoryConfig))
        {
            inventoryConfig = new InventoryConfig();
            characterConfiguration.Inventories[key.Inventory] = inventoryConfig;
        }

        foreach (var set in inventoryConfig.SlotSets) set.SlotIndexes.Remove(key.Slot);
        inventoryConfig.SlotSets.RemoveAll(set => set.SlotIndexes.Count == 0);
        if (ruleId == SlotSet.IgnoreSlotsId) return;

        var targetSet = inventoryConfig.SlotSets.FirstOrDefault(set => set.RuleSetId == ruleId);
        if (targetSet is null)
        {
            targetSet = new SlotSet
            {
                InventoryType = key.Inventory,
                RuleSetId = ruleId,
                Priority = Math.Max(0, System.SystemConfiguration.RuleSets.FindIndex(rule => rule.RuleSetId == ruleId)),
            };
            inventoryConfig.SlotSets.Add(targetSet);
        }
        targetSet.SlotIndexes.Add(key.Slot);
        targetSet.SlotIndexes.Sort();
    }

    private static Guid GetRuleId(SlotKey key)
    {
        if (System.CharacterConfiguration is not { } characterConfiguration) return SlotSet.IgnoreSlotsId;
        if (!characterConfiguration.Inventories.TryGetValue(key.Inventory, out var config)) return SlotSet.IgnoreSlotsId;
        return config.SlotSets.FirstOrDefault(set => set.SlotIndexes.Contains(key.Slot))?.RuleSetId ?? SlotSet.IgnoreSlotsId;
    }

    private static RuleSet? GetRule(Guid id)
        => System.SystemConfiguration.RuleSets.FirstOrDefault(rule => rule.RuleSetId == id);

    private static bool RectanglesIntersect(Vector2 firstMin, Vector2 firstMax, Vector2 secondMin, Vector2 secondMax)
        => firstMin.X <= secondMax.X && firstMax.X >= secondMin.X && firstMin.Y <= secondMax.Y && firstMax.Y >= secondMin.Y;
}

using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game;
using SortaKinda.Classes;
using SortaKinda.Configuration;
using SortaKinda.FilterRules;
using SortaKinda.Localization;

namespace SortaKinda.Windows.UiParts;

public static class ClassicInventoryConfiguration
{
    private static InventoryType selectedArmory = InventoryType.ArmoryMainHand;
    private static readonly InventoryType[] ArmoryInventories = [
        InventoryType.ArmoryMainHand, InventoryType.ArmoryOffHand, InventoryType.ArmoryHead,
        InventoryType.ArmoryBody, InventoryType.ArmoryHands, InventoryType.ArmoryLegs,
        InventoryType.ArmoryFeets, InventoryType.ArmoryEar, InventoryType.ArmoryNeck,
        InventoryType.ArmoryWrist, InventoryType.ArmoryRings, InventoryType.ArmorySoulCrystal,
    ];

    public static void DrawMainInventory()
        => DrawLayout(InventoryRenderer.DrawMainInventoryQuad);

    public static void DrawArmory()
        => DrawLayout(DrawArmoryContent);

    private static void DrawLayout(Action drawInventory)
    {
        ImGui.Spacing();
        var listWidth = Math.Min(410f * ImGuiHelpers.GlobalScale, ImGui.GetContentRegionAvail().X * 0.48f);
        using (var rulesChild = ImRaii.Child("ClassicRules", new Vector2(listWidth, ImGui.GetContentRegionAvail().Y), true))
        {
            if (rulesChild) DrawRuleList();
        }

        ImGui.SameLine();
        using var inventoryChild = ImRaii.Child("ClassicInventory", ImGui.GetContentRegionAvail(), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (!inventoryChild) return;

        ImGui.TextWrapped(Loc.Text("Selection.Help"));
        ImGui.Separator();
        drawInventory();
    }

    private static void DrawRuleList()
    {
        var config = System.SystemConfiguration;
        var buttonSize = ImGuiHelpers.ScaledVector2(24, 24);

        ImGui.TextUnformatted(Loc.Text("Rules.Title"));
        ImGui.SameLine();
        ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(), ImGui.GetContentRegionMax().X - 118f * ImGuiHelpers.GlobalScale));
        if (ImGui.Button(Loc.Text("Sort.All"), new Vector2(118f * ImGuiHelpers.GlobalScale, buttonSize.Y)))
        {
            System.SortingController.LaunchSortTask();
        }

        ImGui.TextDisabled(Loc.Text("Rules.Priority"));
        ImGui.Separator();

        var footerHeight = 34f * ImGuiHelpers.GlobalScale;
        using (var listChild = ImRaii.Child("RuleRows", new Vector2(ImGui.GetContentRegionAvail().X, ImGui.GetContentRegionAvail().Y - footerHeight)))
        {
            if (listChild)
            {
                var unsorted = config.RuleSets.First(rule => rule.RuleSetId == SlotSet.IgnoreSlotsId);
                DrawRuleRow(unsorted, false);
                foreach (var rule in config.RuleSets.Where(rule => rule.RuleSetId != SlotSet.IgnoreSlotsId).ToArray())
                {
                    DrawRuleRow(rule, true);
                }
            }
        }

        if (ImGuiComponents.IconButton(FontAwesomeIcon.FileImport, buttonSize / ImGuiHelpers.GlobalScale))
        {
            PresetManager.LoadFromClipboard();
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.Text("Rules.Import"));

        ImGui.SameLine();
        if (ImGuiComponents.IconButton(FontAwesomeIcon.FileExport, buttonSize / ImGuiHelpers.GlobalScale))
        {
            if (System.WindowSystem.Windows.OfType<ExportScopeWindow>().FirstOrDefault() is { } existing)
            {
                existing.IsOpen = true;
                existing.BringToFront();
            }
            else
            {
                System.WindowSystem.AddWindow(new ExportScopeWindow());
            }
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.Text("Rules.Export"));

        ImGui.SameLine();
        if (ImGui.Button($"+ {Loc.Text("Rules.Add")}", ImGui.GetContentRegionAvail()))
        {
            var index = config.RuleSets.Count;
            var hue = (index * 0.137f) % 1f;
            var color = ColorHelpers.HsvToRgb(new ColorHelpers.HsvaColor(hue, 0.85f, 0.95f, 1f));
            var rule = new RuleSet
            {
                Name = Loc.IsChinese ? $"新规则 {index}" : $"New Rule {index}",
                Color = color,
                FilterRules = [new Anything()],
            };
            config.RuleSets.Add(rule);
            InventoryRenderer.SelectedRuleId = rule.RuleSetId;
            config.Save(false);
        }
    }

    private static void DrawRuleRow(RuleSet rule, bool movable)
    {
        using var id = ImRaii.PushId(rule.RuleSetId.ToString());
        var rowStart = ImGui.GetCursorPos();
        var arrowSize = ImGuiHelpers.ScaledVector2(22, 22);

        if (movable)
        {
            if (ImGui.ArrowButton("up", ImGuiDir.Up)) MoveRule(rule, -1);
            ImGui.SameLine();
            if (ImGui.ArrowButton("down", ImGuiDir.Down)) MoveRule(rule, 1);
            ImGui.SameLine();
        }
        else
        {
            ImGui.Dummy(new Vector2(arrowSize.X * 2 + ImGui.GetStyle().ItemSpacing.X, arrowSize.Y));
            ImGui.SameLine();
        }

        ImGui.ColorButton("color", rule.Color, ImGuiColorEditFlags.NoTooltip, arrowSize);
        ImGui.SameLine();

        var editWidth = movable ? arrowSize.X + ImGui.GetStyle().ItemSpacing.X : 0f;
        var selected = InventoryRenderer.SelectedRuleId == rule.RuleSetId;
        if (ImGui.Selectable(rule.RuleSetId == SlotSet.IgnoreSlotsId ? Loc.Text("Rules.Unsorted") : rule.Name, selected, ImGuiSelectableFlags.None,
                new Vector2(ImGui.GetContentRegionAvail().X - editWidth, arrowSize.Y)))
        {
            InventoryRenderer.SelectedRuleId = rule.RuleSetId;
        }

        if (movable)
        {
            ImGui.SameLine();
            if (ImGuiComponents.IconButton(FontAwesomeIcon.Cog, arrowSize / ImGuiHelpers.GlobalScale))
            {
                OpenRuleEditor(rule);
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.Text("Rules.Edit"));
        }

        ImGui.SetCursorPosY(Math.Max(ImGui.GetCursorPosY(), rowStart.Y + arrowSize.Y + ImGui.GetStyle().ItemSpacing.Y));
    }

    private static void MoveRule(RuleSet rule, int direction)
    {
        var config = System.SystemConfiguration;
        var movable = config.RuleSets.Where(entry => entry.RuleSetId != SlotSet.IgnoreSlotsId).ToList();
        var position = movable.IndexOf(rule);
        var targetPosition = position + direction;
        if (position < 0 || targetPosition < 0 || targetPosition >= movable.Count) return;

        var target = movable[targetPosition];
        var sourceIndex = config.RuleSets.IndexOf(rule);
        var targetIndex = config.RuleSets.IndexOf(target);
        (config.RuleSets[sourceIndex], config.RuleSets[targetIndex]) = (config.RuleSets[targetIndex], config.RuleSets[sourceIndex]);
        InventoryRenderer.SynchronizePriorities();
        config.Save(false);
    }

    private static void OpenRuleEditor(RuleSet rule)
    {
        if (System.WindowSystem.Windows.OfType<RuleEditorWindow>().FirstOrDefault() is { } existing)
        {
            RuleSetConfiguration.SelectRule(rule);
            existing.IsOpen = true;
            existing.BringToFront();
            return;
        }

        System.WindowSystem.AddWindow(new RuleEditorWindow(rule));
    }

    private static void DrawArmoryContent()
    {
        ImGui.SetNextItemWidth(Math.Min(360f * ImGuiHelpers.GlobalScale, ImGui.GetContentRegionAvail().X));
        using (var combo = ImRaii.Combo(Loc.Text("Armory.Select"), selectedArmory.Name))
        {
            if (combo)
            {
                foreach (var inventory in ArmoryInventories)
                {
                    if (ImGui.Selectable(inventory.Name, inventory == selectedArmory)) selectedArmory = inventory;
                }
            }
        }

        ImGui.Spacing();
        InventoryRenderer.DrawArmoryInventory(selectedArmory);
    }
}

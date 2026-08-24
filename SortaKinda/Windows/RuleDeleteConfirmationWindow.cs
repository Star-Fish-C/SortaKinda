using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using SortaKinda.Classes;
using SortaKinda.Configuration;
using SortaKinda.Localization;
using SortaKinda.Windows.UiParts;

namespace SortaKinda.Windows;

public sealed class RuleDeleteConfirmationWindow : Window
{
    private readonly RuleSet rule;

    public RuleDeleteConfirmationWindow(RuleSet rule) : base($"{T("确认删除规则", "Confirm rule deletion")}###DeleteRule{rule.RuleSetId}")
    {
        this.rule = rule;
        Size = new Vector2(460, 180);
        SizeCondition = ImGuiCond.Appearing;
        IsOpen = true;
        RespectCloseHotkey = false;
    }

    public override void Draw()
    {
        var affected = System.CharacterConfiguration?.Inventories.Values
            .SelectMany(inventory => inventory.SlotSets)
            .Where(set => set.RuleSetId == rule.RuleSetId)
            .Sum(set => set.SlotIndexes.Count) ?? 0;

        ImGui.TextWrapped(T(
            $"确定删除“{rule.Name}”吗？受影响的 {affected} 个槽位将恢复为未分类。",
            $"Delete “{rule.Name}”? {affected} assigned slots will return to Unsorted."
        ));
        ImGui.Spacing();

        var width = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
        if (ImGui.Button(T("取消", "Cancel"), new Vector2(width, 32f))) Close();
        ImGui.SameLine();
        if (ImGui.Button(T("确认删除", "Delete"), new Vector2(width, 32f)))
        {
            System.SystemConfiguration.RuleSets.RemoveAll(existing => existing.RuleSetId == rule.RuleSetId);
            if (System.CharacterConfiguration?.PurgeInvalidSlotSets() ?? false) System.CharacterConfiguration.Save();
            System.SystemConfiguration.Save(false);
            RuleSetConfiguration.NotifyDeleted(rule);
            if (InventoryRenderer.SelectedRuleId == rule.RuleSetId) InventoryRenderer.SelectedRuleId = SlotSet.IgnoreSlotsId;
            Close();
        }
    }

    private void Close()
    {
        IsOpen = false;
    }

    public override void OnClose()
    {
        base.OnClose();
        System.WindowSystem.RemoveWindow(this);
    }

    private static string T(string chinese, string english) => Loc.IsChinese ? chinese : english;
}

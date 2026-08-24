using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class EquipLevelFilter : FilteringRuleBase
{
    public override string Label
        => Loc.Term("Equip Level");

    public uint MaxLevel;
    public uint MinLevel;

    public override bool HasConfiguration
        => true;

    public override void DrawConfiguration()
    {
        ImGui.TextWrapped(Loc.IsChinese ? "等级范围包含边界值。\n例如 50 到 50 只匹配 50 级物品。" : "Level values are inclusive.\nFor example, 50 to 50 only matches level 50 items.");

        ImGuiHelpers.ScaledDummy(10.0f);

        ImGui.Text(Loc.IsChinese ? "最低等级" : "Min Level");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
        ImGui.InputUInt("##MinLevel", ref MinLevel);

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            System.SystemConfiguration.Save();
        }

        ImGui.Spacing();

        ImGui.Text(Loc.IsChinese ? "最高等级" : "Max Level");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
        ImGui.InputUInt("##MaxLevel", ref MaxLevel);

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            System.SystemConfiguration.Save();
        }
    }

    protected override unsafe bool EvaluateItem(InventoryItem* item)
        => item->EquipLevel >= MinLevel && item->EquipLevel <= MaxLevel;
}

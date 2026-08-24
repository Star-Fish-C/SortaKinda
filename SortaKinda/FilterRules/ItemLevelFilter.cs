using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class ItemLevelFilter : FilteringRuleBase
{
    public override string Label
        => Loc.Term("Item Level");

    public uint MaxLevel;
    public uint MinLevel;

    public override bool HasConfiguration
        => true;

    public override void DrawConfiguration()
    {
        ImGui.TextWrapped(Loc.IsChinese ? "品级范围包含边界值。\n例如 50 到 50 只匹配品级 50 的物品。" : "Item-level values are inclusive.\nFor example, 50 to 50 only matches item level 50.");

        ImGuiHelpers.ScaledDummy(10.0f);

        ImGui.Text(Loc.IsChinese ? "最低品级" : "Min Item Level");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
        ImGui.InputUInt("##MinLevel", ref MinLevel);

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            System.SystemConfiguration.Save();
        }

        ImGui.Spacing();

        ImGui.Text(Loc.IsChinese ? "最高品级" : "Max Item Level");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
        ImGui.InputUInt("##MaxLevel", ref MaxLevel);

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            System.SystemConfiguration.Save();
        }
    }

    protected override unsafe bool EvaluateItem(InventoryItem* item)
        => item->ItemLevel >= MinLevel && item->ItemLevel <= MaxLevel;
}

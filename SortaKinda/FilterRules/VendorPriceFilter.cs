using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class VendorPriceFilter : FilteringRuleBase
{
    public override string Label
        => Loc.Term("Vendor Price");

    public uint MaxPrice;
    public uint MinPrice;

    public override bool HasConfiguration
        => true;

    public override void DrawConfiguration()
    {
        ImGui.TextWrapped(Loc.IsChinese ? "价格范围包含边界值。\n例如 5000 到 5000 只匹配售价为 5000 金币的物品。" : "Price values are inclusive.\nFor example, 5000 to 5000 only matches a sell price of 5000 gil.");

        ImGuiHelpers.ScaledDummy(10.0f);

        ImGui.Text(Loc.IsChinese ? "最低价格" : "Min Price");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
        ImGui.InputUInt("##MinLevel", ref MinPrice);

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            System.SystemConfiguration.Save();
        }

        ImGui.Spacing();

        ImGui.Text(Loc.IsChinese ? "最高价格" : "Max Price");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
        ImGui.InputUInt("##MaxLevel", ref MaxPrice);

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            System.SystemConfiguration.Save();
        }
    }

    protected override unsafe bool EvaluateItem(InventoryItem* item)
        => item->SellPrice <= MaxPrice && item->SellPrice >= MinPrice;
}

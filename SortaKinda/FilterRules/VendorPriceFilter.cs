using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class VendorPriceFilter : FilteringRuleBase {
	public override string Label
		=> Loc.T("Filter.VendorPrice");

	public uint MaxPrice;
	public uint MinPrice;

	public override bool HasConfiguration
		=> true;

	public override void DrawConfiguration() {
		ImGui.TextWrapped(Loc.T("Filter.PriceInclusiveHelp"));

		ImGuiHelpers.ScaledDummy(10.0f);

		ImGui.Text(Loc.T("Filter.MinPrice"));

		ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
		ImGui.InputUInt("##MinLevel", ref MinPrice);

		if (ImGui.IsItemDeactivatedAfterEdit()) {
			System.SystemConfiguration.Save();
		}

		ImGui.Spacing();

		ImGui.Text(Loc.T("Filter.MaxPrice"));

		ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
		ImGui.InputUInt("##MaxLevel", ref MaxPrice);

		if (ImGui.IsItemDeactivatedAfterEdit()) {
			System.SystemConfiguration.Save();
		}
	}

	protected override unsafe bool EvaluateItem(InventoryItem* item)
		=> item->SellPrice <= MaxPrice && item->SellPrice >= MinPrice;
}

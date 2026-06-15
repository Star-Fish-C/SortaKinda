using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class ItemLevelFilter : FilteringRuleBase {
	public override string Label
		=> Loc.T("Filter.ItemLevel");

	public uint MaxLevel;
	public uint MinLevel;

	public override bool HasConfiguration
		=> true;

	public override void DrawConfiguration() {
		ImGui.TextWrapped(Loc.T("Filter.LevelInclusiveHelp"));

		ImGuiHelpers.ScaledDummy(10.0f);

		ImGui.Text(Loc.T("Filter.MinItemLevel"));

		ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
		ImGui.InputUInt("##MinLevel", ref MinLevel);

		if (ImGui.IsItemDeactivatedAfterEdit()) {
			System.SystemConfiguration.Save();
		}

		ImGui.Spacing();

		ImGui.Text(Loc.T("Filter.MaxItemLevel"));

		ImGui.SameLine(ImGui.GetContentRegionAvail().X * 1.0f / 3.0f);
		ImGui.InputUInt("##MaxLevel", ref MaxLevel);

		if (ImGui.IsItemDeactivatedAfterEdit()) {
			System.SystemConfiguration.Save();
		}
	}

	protected override unsafe bool EvaluateItem(InventoryItem* item)
		=> item->ItemLevel >= MinLevel && item->ItemLevel <= MaxLevel;
}

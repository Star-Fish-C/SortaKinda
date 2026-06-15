using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.FFXIV.Client.Game;
using SortaKinda.Windows.UiParts;

namespace SortaKinda.Windows;

public class ConfigWindow : Window {
	internal static InventoryType SelectedInventory = InventoryType.Inventory1;

	public ConfigWindow() : base(Loc.T("Window.Config")) {
		SizeConstraints = new WindowSizeConstraints {
			MinimumSize = new Vector2(725.0f, 650.0f),
			MaximumSize = new Vector2(float.MaxValue, 650.0f),
		};

		SelectedInventory = System.SystemConfiguration.LastSelectedInventory;
	}

	public override void Draw() {
		using var tabBar = ImRaii.TabBar("TabBar", ImGuiTabBarFlags.Reorderable);
		if (!tabBar) return;

		DrawRuleSetTab();
		DrawSlotSetTab();
		DrawOptionsTab();
	}

	private static void DrawRuleSetTab() {
		using var ruleSetTab = ImRaii.TabItem(Loc.T("Tab.RuleSets"));
		if (!ruleSetTab) return;

		ImGui.Spacing();

		using var child = ImRaii.Child("TabChild", ImGui.GetContentRegionAvail());
		if (!child) return;

		RuleSetConfiguration.Draw();
	}

	private static void DrawSlotSetTab() {
		using var slotSetTab = ImRaii.TabItem(Loc.T("Tab.SlotSets"));
		if (!slotSetTab) return;

		ImGui.Spacing();

		using var child = ImRaii.Child("TabChild", ImGui.GetContentRegionAvail());
		if (!child) return;

		SlotSetConfiguration.Draw();
	}

	private static void DrawOptionsTab() {
		using var optionsTab = ImRaii.TabItem(Loc.T("Tab.Options"));
		if (!optionsTab) return;

		ImGui.Spacing();

		using var child = ImRaii.Child("TabChild", ImGui.GetContentRegionAvail());
		if (!child) return;

		GeneralConfiguration.Draw();
	}
}

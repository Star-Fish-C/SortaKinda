using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using SortaKinda.Configuration;

namespace SortaKinda.Windows.UiParts;

public static class GeneralConfiguration {
	public static void Draw() {
		var config = System.SystemConfiguration;
		using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(6.0f, 6.0f));

		ImGui.Text(Loc.T("Config.SortingTriggers"));
		ImGui.Separator();

		var configChanged = ImGui.Checkbox(Loc.T("Config.SortOnItemAdded"), ref config.SortOnItemAdded);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnItemRemoved"), ref config.SortOnItemRemoved);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnItemChanged"), ref config.SortOnItemChanged);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnItemMoved"), ref config.SortOnItemMoved);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnItemMerged"), ref config.SortOnItemMerged);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnItemSplit"), ref config.SortOnItemSplit);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnZoneChanged"), ref config.SortOnZoneChange);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnJobChanged"), ref config.SortOnJobChange);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnLogin"), ref config.SortOnLogin);
		configChanged |= ImGui.Checkbox(Loc.T("Config.SortOnConfigChanged"), ref config.SortOnConfigChange);

		ImGuiHelpers.ScaledDummy(10.0f);
		ImGui.Text(Loc.T("Config.Advanced"));
		ImGui.Separator();

		configChanged |= ImGui.Checkbox(Loc.T("Config.EnableAdvancedLogging"), ref config.EnableSortLogging);

		ImGuiHelpers.ScaledDummy(10.0f);
		ImGui.Text(Loc.T("Config.UnassignedSlotOrdering"));
		ImGui.Separator();

		configChanged |= ImGui.Checkbox(Loc.T("Action.Enable"), ref config.EnableUnassignedOrdering);
		configChanged |= DrawOrderingCombo(config);
		configChanged |= DrawOrderingReverseButton(config);

		if (configChanged) {
			config.Save();
		}
	}

	private static bool DrawOrderingCombo(SystemConfiguration config) {
		ImGui.SameLine();
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 20.0f * ImGuiHelpers.GlobalScale);

		ImGui.SetNextItemWidth(200.0f * ImGuiHelpers.GlobalScale);
		using var combo = ImRaii.Combo("##Ordering", config.UnassignedSlotOrdering.Label, ImGuiComboFlags.HeightLarge);
		if (!combo) return false;

		foreach (var option in System.GetOrderingRules()) {
			if (ImGui.Selectable(option.Label)) {
				config.UnassignedSlotOrdering = option;
				return true;
			}
		}

		return false;
	}

	private static bool DrawOrderingReverseButton(SystemConfiguration config) {
		var ordering = config.UnassignedSlotOrdering;

		ImGui.SameLine();
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 20.0f * ImGuiHelpers.GlobalScale);

		if (ImGui.Button(ordering.ButtonLabel, new Vector2(200.0f * ImGuiHelpers.GlobalScale, 22.0f * ImGuiHelpers.GlobalScale))) {
			ordering.IsReversed = !ordering.IsReversed;
			return true;
		}

		return false;
	}
}

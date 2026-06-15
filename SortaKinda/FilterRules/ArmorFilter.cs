using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class ArmorFilter : FilteringRuleBase {
	public override string Label
		=> Loc.T("Filter.Armor");

	protected override unsafe bool EvaluateItem(InventoryItem* item)
		=> item->IsArmor;
}

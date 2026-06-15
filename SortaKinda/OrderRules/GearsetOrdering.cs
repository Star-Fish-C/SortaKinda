using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class GearsetOrdering : OrderingRuleBase {
	public override string Label
		=> Loc.T("Ordering.Gearset");

	protected override string NotReversedLabel
		=> Loc.T("Ordering.GearsetItem");

	protected override string ReversedLabel
		=> Loc.T("Ordering.NotGearsetItem");

	public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
		=> right->IsGearsetItem.CompareTo(left->IsGearsetItem);
}

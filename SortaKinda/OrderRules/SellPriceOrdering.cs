using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class SellPriceOrdering : OrderingRuleBase {
	public override string Label
		=> Loc.T("Ordering.SellPrice");

	protected override string NotReversedLabel
		=> Loc.T("Ordering.Low");

	protected override string ReversedLabel
		=> Loc.T("Ordering.High");

	public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
		=> left->SellPrice.CompareTo(right->SellPrice);
}

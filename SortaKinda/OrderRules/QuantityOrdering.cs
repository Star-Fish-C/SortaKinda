using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class QuantityOrdering : OrderingRuleBase {
	public override string Label
		=> Loc.T("Ordering.Quantity");

	protected override string NotReversedLabel
		=> Loc.T("Ordering.Low");

	protected override string ReversedLabel
		=> Loc.T("Ordering.High");

	public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
		=> left->Quantity.CompareTo(right->Quantity);
}

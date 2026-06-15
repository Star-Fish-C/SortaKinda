using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class RarityOrdering : OrderingRuleBase {
	public override string Label
		=> Loc.T("Ordering.Rarity");

	protected override string NotReversedLabel
		=> Loc.T("Ordering.Common");

	protected override string ReversedLabel
		=> Loc.T("Ordering.Relic");

	public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
		=> left->ItemRarity.CompareTo(right->ItemRarity);
}

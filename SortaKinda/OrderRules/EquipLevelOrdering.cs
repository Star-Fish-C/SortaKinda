using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class EquipLevelOrdering : OrderingRuleBase {
	public override string Label
		=> Loc.T("Ordering.EquipLevel");

	protected override string NotReversedLabel
		=> Loc.T("Ordering.High");

	protected override string ReversedLabel
		=> Loc.T("Ordering.Low");

	public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
		=> right->EquipLevel.CompareTo(left->EquipLevel);
}

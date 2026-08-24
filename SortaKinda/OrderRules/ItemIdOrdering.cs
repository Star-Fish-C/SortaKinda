using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class ItemIdOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Item Id");

    protected override string NotReversedLabel
        => Loc.Term("High");

    protected override string ReversedLabel
        => Loc.Term("Low");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => right->ItemId.CompareTo(left->ItemId);
}

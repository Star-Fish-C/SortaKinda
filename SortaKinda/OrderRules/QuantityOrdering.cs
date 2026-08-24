using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class QuantityOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Quantity");

    protected override string NotReversedLabel
        => Loc.Term("Low");

    protected override string ReversedLabel
        => Loc.Term("High");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => left->Quantity.CompareTo(right->Quantity);
}

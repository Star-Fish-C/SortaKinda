using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class SellPriceOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Vendor Sell Price");

    protected override string NotReversedLabel
        => Loc.Term("Low");

    protected override string ReversedLabel
        => Loc.Term("High");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => left->SellPrice.CompareTo(right->SellPrice);
}

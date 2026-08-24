using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class QualityOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Quality");

    protected override string NotReversedLabel
        => Loc.Term("NQ");

    protected override string ReversedLabel
        => Loc.Term("HQ");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => left->IsHighQuality().CompareTo(right->IsHighQuality());
}

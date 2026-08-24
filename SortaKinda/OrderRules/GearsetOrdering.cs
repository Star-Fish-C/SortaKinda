using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class GearsetOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Gearset");

    protected override string NotReversedLabel
        => Loc.Term("Gearset");

    protected override string ReversedLabel
        => Loc.Term("Not");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => right->IsGearsetItem.CompareTo(left->IsGearsetItem);
}

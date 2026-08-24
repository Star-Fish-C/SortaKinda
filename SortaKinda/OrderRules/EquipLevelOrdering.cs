using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class EquipLevelOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Equip Level");

    protected override string NotReversedLabel
        => Loc.Term("High");

    protected override string ReversedLabel
        => Loc.Term("Low");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => right->EquipLevel.CompareTo(left->EquipLevel);
}

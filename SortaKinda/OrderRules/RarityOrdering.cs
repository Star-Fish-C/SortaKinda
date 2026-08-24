using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class RarityOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Rarity");

    protected override string NotReversedLabel
        => Loc.Term("Common");

    protected override string ReversedLabel
        => Loc.Term("Relic");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => left->ItemRarity.CompareTo(right->ItemRarity);
}

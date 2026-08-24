using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class AlphabeticalOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Alphabetical");

    protected override string NotReversedLabel
       => Loc.Term("A");

    protected override string ReversedLabel
        => Loc.Term("Z");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => string.Compare(left->Name, right->Name, StringComparison.OrdinalIgnoreCase);
}

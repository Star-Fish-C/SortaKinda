using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class Anything : FilteringRuleBase
{
    public override bool IsValid
        => true;

    public override string Label
        => Loc.Term("Anything");

    protected override unsafe bool EvaluateItem(InventoryItem* item)
        => true;
}

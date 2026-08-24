using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class UntradableFilter : FilteringRuleBase
{
    public override string Label
        => Loc.Term("Untradable");

    protected override unsafe bool EvaluateItem(InventoryItem* item)
        => item->IsUntradable;
}

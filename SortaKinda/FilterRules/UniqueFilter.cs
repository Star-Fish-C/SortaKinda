using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class UniqueFilter : FilteringRuleBase {
	public override string Label
		=> Loc.T("Filter.Unique");

	protected override unsafe bool EvaluateItem(InventoryItem* item)
		=> item->IsUnique;
}

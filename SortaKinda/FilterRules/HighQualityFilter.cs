using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class HighQualityFilter : FilteringRuleBase {
	public override string Label
		=> Loc.T("Filter.HighQuality");

	protected override unsafe bool EvaluateItem(InventoryItem* item)
		=> item->IsHighQuality();
}

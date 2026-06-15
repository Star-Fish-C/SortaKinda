using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class WeaponFilter : FilteringRuleBase {
	public override string Label
		=> Loc.T("Filter.Weapon");

	protected override unsafe bool EvaluateItem(InventoryItem* item)
		=> item->IsWeapon;
}

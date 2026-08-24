using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.OrderRules;

public class ItemUiCategoryOrdering : OrderingRuleBase
{
    public override string Label
        => Loc.Term("Item Ui Category");

    protected override string NotReversedLabel
        => Loc.Term("Low");

    protected override string ReversedLabel
        => Loc.Term("High");

    public override unsafe int Compare(InventoryItem* left, InventoryItem* right)
        => left->UiCategory.RowId.CompareTo(right->UiCategory.RowId);
}

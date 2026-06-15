using SortaKinda.OrderRules;

namespace SortaKinda.Windows;

public class OrderingSelectWindow() : SelectionWindowBase<OrderingRuleBase>(Loc.T("Window.OrderingSelection")) {

	protected override string GetLabelForOption(OrderingRuleBase option)
		=> option.Label;
}

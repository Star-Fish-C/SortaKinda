using SortaKinda.FilterRules;

namespace SortaKinda.Windows;

public class FilterSelectWindow() : SelectionWindowBase<FilteringRuleBase>(Loc.T("Window.FilterSelection")) {

	protected override string GetLabelForOption(FilteringRuleBase option)
		=> option.Label;
}

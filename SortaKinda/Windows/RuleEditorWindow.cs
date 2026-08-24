using System.Numerics;
using Dalamud.Interface.Windowing;
using SortaKinda.Configuration;
using SortaKinda.Localization;
using SortaKinda.Windows.UiParts;

namespace SortaKinda.Windows;

public sealed class RuleEditorWindow : Window
{
    public RuleEditorWindow(RuleSet ruleSet) : base($"{Loc.Text("Editor.Title")}###SortaKindaRuleEditor")
    {
        RuleSetConfiguration.SelectRule(ruleSet);
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(620, 600),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
        IsOpen = true;
    }

    public override void Draw()
        => RuleSetConfiguration.DrawSelectedEditor();

    public override void OnClose()
    {
        System.SystemConfiguration.Save(false);
        System.WindowSystem.RemoveWindow(this);
    }
}

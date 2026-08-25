using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using SortaKinda.Localization;
using SortaKinda.Windows.UiParts;

namespace SortaKinda.Windows;

public sealed class ConfigWindow : Window
{
    public ConfigWindow() : base($"{Loc.Text("Window.Title")}###SortaKindaConfig")
    {
        // Selection is performed by dragging across slots. The configuration window
        // must never interpret that gesture as a request to move the window itself.
        Flags |= ImGuiWindowFlags.NoMove;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(880, 690),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public override void Draw()
    {
        using var tabBar = ImRaii.TabBar("ClassicTabs");
        if (!tabBar) return;

        using (var mainTab = ImRaii.TabItem(Loc.Text("Tab.MainInventory")))
        {
            if (mainTab) ClassicInventoryConfiguration.DrawMainInventory();
        }

        using (var armoryTab = ImRaii.TabItem(Loc.Text("Tab.Armory")))
        {
            if (armoryTab) ClassicInventoryConfiguration.DrawArmory();
        }

        using (var settingsTab = ImRaii.TabItem(Loc.Text("Tab.Settings")))
        {
            if (settingsTab)
            {
                ImGui.Spacing();
                GeneralConfiguration.Draw();
            }
        }
    }
}

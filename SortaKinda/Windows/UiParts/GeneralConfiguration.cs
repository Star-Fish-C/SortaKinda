using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using SortaKinda.Configuration;
using SortaKinda.Localization;

namespace SortaKinda.Windows.UiParts;

public static class GeneralConfiguration
{
    public static void Draw()
    {
        var config = System.SystemConfiguration;
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(6.0f, 6.0f));

        ImGui.Text(T("自动整理触发条件", "Sorting Triggers"));
        ImGui.Separator();

        var configChanged = ImGui.Checkbox(T("获得物品时", "Sort on Item Added"), ref config.SortOnItemAdded);
        configChanged |= ImGui.Checkbox(T("失去物品时", "Sort on Item Removed"), ref config.SortOnItemRemoved);
        configChanged |= ImGui.Checkbox(T("物品变化时", "Sort on Item Changed"), ref config.SortOnItemChanged);
        configChanged |= ImGui.Checkbox(T("移动物品时", "Sort on Item Moved"), ref config.SortOnItemMoved);
        configChanged |= ImGui.Checkbox(T("合并物品时", "Sort on Item Merged"), ref config.SortOnItemMerged);
        configChanged |= ImGui.Checkbox(T("拆分物品时", "Sort on Item Split"), ref config.SortOnItemSplit);
        configChanged |= ImGui.Checkbox(T("切换区域时", "Sort on Zone Changed"), ref config.SortOnZoneChange);
        configChanged |= ImGui.Checkbox(T("切换职业时", "Sort on Job Changed"), ref config.SortOnJobChange);
        configChanged |= ImGui.Checkbox(T("登录时", "Sort on Login"), ref config.SortOnLogin);
        configChanged |= ImGui.Checkbox(T("修改配置时", "Sort on Config Changed"), ref config.SortOnConfigChange);

        ImGuiHelpers.ScaledDummy(10.0f);
        ImGui.Text(T("高级设置", "Advanced"));
        ImGui.Separator();

        configChanged |= ImGui.Checkbox(T("启用详细整理日志", "Enable Advanced Logging"), ref config.EnableSortLogging);
        configChanged |= ImGui.Checkbox(Loc.Text("Settings.NativeSort"), ref config.EnableNativeSortOverride);

        ImGui.SetNextItemWidth(260.0f * ImGuiHelpers.GlobalScale);
        using (var language = ImRaii.Combo(Loc.Text("Settings.Language"), LanguageName(config.Language)))
        {
            if (language)
            {
                configChanged |= SelectLanguage(config, LanguageMode.Automatic, Loc.Text("Settings.Automatic"));
                configChanged |= SelectLanguage(config, LanguageMode.SimplifiedChinese, Loc.Text("Settings.Chinese"));
                configChanged |= SelectLanguage(config, LanguageMode.English, Loc.Text("Settings.English"));
            }
        }

        ImGuiHelpers.ScaledDummy(10.0f);
        ImGui.Text(T("未分类槽位排序", "Unassigned Slot Ordering"));
        ImGui.Separator();

        configChanged |= ImGui.Checkbox(T("启用", "Enable"), ref config.EnableUnassignedOrdering);
        configChanged |= DrawOrderingCombo(config);
        configChanged |= DrawOrderingReverseButton(config);

        if (configChanged)
        {
            config.Save(false);
        }
    }

    private static string T(string chinese, string english) => Loc.IsChinese ? chinese : english;

    private static string LanguageName(LanguageMode mode) => mode switch
    {
        LanguageMode.Automatic => Loc.Text("Settings.Automatic"),
        LanguageMode.SimplifiedChinese => Loc.Text("Settings.Chinese"),
        _ => Loc.Text("Settings.English"),
    };

    private static bool SelectLanguage(SystemConfiguration config, LanguageMode mode, string label)
    {
        if (!ImGui.Selectable(label, config.Language == mode)) return false;
        config.Language = mode;
        return true;
    }

    private static bool DrawOrderingCombo(SystemConfiguration config)
    {
        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 20.0f * ImGuiHelpers.GlobalScale);

        ImGui.SetNextItemWidth(200.0f * ImGuiHelpers.GlobalScale);
        using var combo = ImRaii.Combo("##Ordering", config.UnassignedSlotOrdering.Label, ImGuiComboFlags.HeightLarge);
        if (!combo) return false;

        foreach (var option in System.GetOrderingRules())
        {
            if (ImGui.Selectable(option.Label))
            {
                config.UnassignedSlotOrdering = option;
                return true;
            }
        }

        return false;
    }

    private static bool DrawOrderingReverseButton(SystemConfiguration config)
    {
        var ordering = config.UnassignedSlotOrdering;

        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 20.0f * ImGuiHelpers.GlobalScale);

        if (ImGui.Button(ordering.ButtonLabel, new Vector2(200.0f * ImGuiHelpers.GlobalScale, 22.0f * ImGuiHelpers.GlobalScale)))
        {
            ordering.IsReversed = !ordering.IsReversed;
            return true;
        }

        return false;
    }
}

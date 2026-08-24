using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using SortaKinda.Configuration;

namespace SortaKinda.Localization;

public static class Loc
{
    private static readonly HashSet<string> ReportedMissingKeys = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Terms = new(StringComparer.Ordinal)
    {
        ["Anything"] = "任意物品",
        ["Armor"] = "防具",
        ["ClassJob"] = "职业",
        ["Collectable"] = "收藏品",
        ["Dyeable"] = "可染色",
        ["Equip Level"] = "装备等级",
        ["Gearset"] = "装备套装",
        ["High Quality"] = "高品质",
        ["Item Id"] = "物品 ID",
        ["Item Level"] = "物品品级",
        ["Item UI Category"] = "物品分类",
        ["Item Ui Category"] = "物品分类",
        ["Name"] = "名称",
        ["Rarity"] = "稀有度",
        ["Repairable"] = "可修理",
        ["Unique"] = "唯一",
        ["Untradable"] = "不可交易",
        ["Vendor Price"] = "商店价格",
        ["Vendor Sell Price"] = "出售价格",
        ["Weapon"] = "武器",
        ["Alphabetical"] = "按名称",
        ["Quality"] = "品质",
        ["Quantity"] = "数量",
        ["Low"] = "低",
        ["High"] = "高",
        ["Common"] = "普通",
        ["Relic"] = "遗物",
        ["Not"] = "非套装",
        ["NQ"] = "普通品质",
        ["HQ"] = "高品质",
    };
    private static readonly Dictionary<string, string> Chinese = new(StringComparer.Ordinal)
    {
        ["Window.Title"] = "SortaKinda - 配置",
        ["Tab.MainInventory"] = "主背包",
        ["Tab.Armory"] = "兵装库",
        ["Tab.Settings"] = "通用设置",
        ["Rules.Title"] = "排序规则",
        ["Rules.Unsorted"] = "未分类",
        ["Rules.Add"] = "新增规则",
        ["Rules.Edit"] = "编辑规则",
        ["Rules.Import"] = "从剪贴板导入",
        ["Rules.Export"] = "导出到剪贴板",
        ["Rules.Priority"] = "列表中越靠后的规则优先级越高。",
        ["Sort.All"] = "整理全部",
        ["Selection.Help"] = "先在左侧选择规则，再单击或拖动右侧格子。右键清除，Ctrl+Z/Ctrl+Y 撤销或重做。",
        ["Armory.Select"] = "兵装库分类",
        ["Settings.Language"] = "界面语言",
        ["Settings.Automatic"] = "跟随 Dalamud",
        ["Settings.Chinese"] = "简体中文",
        ["Settings.English"] = "English",
        ["Settings.NativeSort"] = "接管游戏原生整理菜单（实验性）",
        ["Editor.Title"] = "排序规则编辑",
        ["Common.Close"] = "关闭",
    };

    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["Window.Title"] = "SortaKinda - Configuration",
        ["Tab.MainInventory"] = "Main Inventory",
        ["Tab.Armory"] = "Armory Inventory",
        ["Tab.Settings"] = "General Settings",
        ["Rules.Title"] = "Sorting Rules",
        ["Rules.Unsorted"] = "Unsorted",
        ["Rules.Add"] = "Add Rule",
        ["Rules.Edit"] = "Edit Rule",
        ["Rules.Import"] = "Import from Clipboard",
        ["Rules.Export"] = "Export to Clipboard",
        ["Rules.Priority"] = "Rules lower in the list have higher priority.",
        ["Sort.All"] = "Sort All",
        ["Selection.Help"] = "Select a rule on the left, then click or drag slots. Right-click clears; Ctrl+Z/Ctrl+Y undo or redo.",
        ["Armory.Select"] = "Armory Category",
        ["Settings.Language"] = "Language",
        ["Settings.Automatic"] = "Follow Dalamud",
        ["Settings.Chinese"] = "简体中文",
        ["Settings.English"] = "English",
        ["Settings.NativeSort"] = "Override native Sort command (experimental)",
        ["Editor.Title"] = "Sorting Rule Editor",
        ["Common.Close"] = "Close",
    };

    public static bool IsChinese => System.SystemConfiguration.Language switch
    {
        LanguageMode.SimplifiedChinese => true,
        LanguageMode.English => false,
        _ => SortaKinda.PluginInterface.UiLanguage.StartsWith("zh", StringComparison.OrdinalIgnoreCase),
    };

    public static string Text(string key)
    {
        var primary = IsChinese ? Chinese : English;
        if (primary.TryGetValue(key, out var value)) return value;
        if (English.TryGetValue(key, out value)) return value;
        if (ReportedMissingKeys.Add(key)) IPluginLog.Get().Warning($"Missing localization key: {key}");
        return key;
    }

    public static string Term(string english)
        => IsChinese && Terms.TryGetValue(english, out var translated) ? translated : english;
}

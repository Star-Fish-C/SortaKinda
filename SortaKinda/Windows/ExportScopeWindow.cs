using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using SortaKinda.Classes;
using SortaKinda.Localization;

namespace SortaKinda.Windows;

public sealed class ExportScopeWindow : Window
{
    public ExportScopeWindow() : base($"{T("选择导出内容", "Choose export contents")}###SortaKindaExportScope")
    {
        Size = new Vector2(430, 220);
        SizeCondition = ImGuiCond.Appearing;
        IsOpen = true;
    }

    public override void Draw()
    {
        ImGui.TextWrapped(T("导出码带有 V4 版本标记，并使用压缩 JSON。", "Export codes use versioned, compressed V4 JSON."));
        ImGui.Spacing();
        DrawButton(PresetScope.Rules, T("仅共享规则", "Shared rules only"));
        DrawButton(PresetScope.Layout, T("仅当前角色布局", "Current character layout only"));
        DrawButton(PresetScope.Full, T("完整配置", "Full configuration"));
    }

    private void DrawButton(PresetScope scope, string label)
    {
        if (!ImGui.Button(label, new Vector2(ImGui.GetContentRegionAvail().X, 34f))) return;
        PresetManager.SaveToClipboard(scope);
        IsOpen = false;
    }

    public override void OnClose()
    {
        base.OnClose();
        System.WindowSystem.RemoveWindow(this);
    }

    private static string T(string chinese, string english) => Loc.IsChinese ? chinese : english;
}

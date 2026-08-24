using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using SortaKinda.Classes;
using SortaKinda.Localization;
using SortaKinda.Utilities;

namespace SortaKinda.Windows;

public sealed class MigrationSourceWindow : Window
{
    private string? error;

    public MigrationSourceWindow() : base($"{T("选择配置迁移来源", "Choose migration source")}###SortaKindaMigration")
    {
        Size = new Vector2(520, 250);
        SizeCondition = ImGuiCond.FirstUseEver;
        RespectCloseHotkey = false;
        IsOpen = true;
    }

    public override void Draw()
    {
        WindowName = $"{T("选择配置迁移来源", "Choose migration source")}###SortaKindaMigration";
        ImGui.TextWrapped(T(
            "检测到旧版 2.x 与主库 3.x 配置。请选择 V4 的基础来源；另一来源不会删除，之后仍可通过导入码添加规则。",
            "Both 2.x and 3.x configurations were found. Choose the base source for V4. Neither source will be deleted."
        ));
        ImGui.Spacing();

        var loggedIn = IClientState.Get().IsLoggedIn;
        if (!loggedIn) ImGui.TextDisabled(T("请先登录角色再继续。", "Log in with a character to continue."));
        if (error is not null) ImGui.TextColored(new Vector4(1f, 0.35f, 0.35f, 1f), error);

        using (ImRaii.Disabled(!loggedIn))
        {
            var width = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
            if (ImGui.Button(T("使用 3.x 配置", "Use 3.x configuration"), new Vector2(width, 42f))) Resolve(true);
            ImGui.SameLine();
            if (ImGui.Button(T("使用 2.x 旧版配置", "Use legacy 2.x configuration"), new Vector2(width, 42f))) Resolve(false);
        }
    }

    private void Resolve(bool useV3)
    {
        if (ConfigurationMigrator.ResolvePendingSource(useV3))
        {
            IsOpen = false;
            InventoryRenderer.ResetEditingSession();
        }
        else
        {
            error = T("迁移失败，原配置未被修改；请查看 Dalamud 日志。", "Migration failed; source files were not modified. Check the Dalamud log.");
        }
    }

    private static string T(string chinese, string english) => Loc.IsChinese ? chinese : english;
}

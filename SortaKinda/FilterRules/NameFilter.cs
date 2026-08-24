using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace SortaKinda.FilterRules;

public class NameFilter : FilteringRuleBase
{

    public override string Label
        => Loc.Term("Name");

    // Note, stored as regex strings.
    public List<string> Names = [];

    private string newRegexString = string.Empty;
    private bool addButtonEnabled;
    private bool refocusInput;

    public override bool HasConfiguration
        => true;

    public override void DrawConfiguration()
    {
        DrawTextInputChild();
        DrawOptionsChild();
    }

    private void DrawTextInputChild()
    {
        var childSize = new Vector2(ImGui.GetContentRegionAvail().X, 22.0f * ImGuiHelpers.GlobalScale);
        using var child = ImRaii.Child("InputString", childSize);
        if (!child) return;

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - 22.0f * ImGuiHelpers.GlobalScale - ImGui.GetStyle().ItemSpacing.X);

        if (refocusInput)
        {
            ImGui.SetKeyboardFocusHere();
            refocusInput = false;
        }

        var textSubmitted = ImGui.InputTextWithHint("##FilterString", Loc.IsChinese ? "名称正则表达式" : "Name regex", ref newRegexString, flags: ImGuiInputTextFlags.EnterReturnsTrue | ImGuiInputTextFlags.AutoSelectAll);

        if (ImGui.IsItemEdited())
        {
            try
            {
                if (newRegexString is "")
                {
                    addButtonEnabled = false;
                }
                else
                {
                    _ = new Regex(newRegexString, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
                    addButtonEnabled = true;
                }
            }
            catch (ArgumentException)
            {
                addButtonEnabled = false;
            }
        }

        ImGui.SameLine();
        using (ImRaii.Disabled(!addButtonEnabled))
        {
            if (ImGuiComponents.IconButton(FontAwesomeIcon.Plus, ImGui.GetContentRegionAvail() / ImGuiHelpers.GlobalScale) || (textSubmitted && addButtonEnabled))
            {
                Names.Add(newRegexString);
                newRegexString = string.Empty;
                System.SystemConfiguration.Save();
            }
        }

        if (textSubmitted)
        {
            refocusInput = true;
            newRegexString = string.Empty;
        }

        if (!string.IsNullOrEmpty(newRegexString) && !addButtonEnabled)
        {
            ImGui.TextColored(KnownColor.OrangeRed.Vector(), Loc.IsChinese ? "正则表达式无效" : "Invalid regular expression");
        }
    }

    private void DrawOptionsChild()
    {
        using var child = ImRaii.Child("CurrentOptions", ImGui.GetContentRegionAvail());
        if (!child) return;

        string? toRemove = null;

        foreach (var (index, option) in Names.Index())
        {
            using var id = ImRaii.PushId($"{option}{index}");

            if (ImGuiComponents.IconButton(FontAwesomeIcon.Trash))
            {
                toRemove = option;
            }

            ImGui.SameLine();

            ImGui.AlignTextToFramePadding();
            try
            {
                _ = new Regex(option, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
                ImGui.Text(option);
            }
            catch (ArgumentException)
            {
                ImGui.TextColored(KnownColor.OrangeRed.Vector(), $"{option} ({(Loc.IsChinese ? "无效" : "invalid")})");
            }
        }

        if (toRemove is { } removalString)
        {
            Names.Remove(removalString);
            System.SystemConfiguration.Save();
        }
    }

    protected override unsafe bool EvaluateItem(InventoryItem* item)
    {
        var itemName = item->Name;

        return Names.Any(name => Regex.IsMatch(itemName, name, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase));
    }
}

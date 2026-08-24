using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game;
using SortaKinda.Configuration;

namespace SortaKinda.Classes;

public class PresetContainer
{
    public int Version = 4;
    public PresetScope Scope = PresetScope.Rules;
    public List<RuleSet> RuleSets = [];
    public Dictionary<InventoryType, InventoryConfig>? Inventories;
}

public enum PresetScope
{
    Rules,
    Layout,
    Full,
}

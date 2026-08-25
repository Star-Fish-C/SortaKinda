using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dalamud.Utility;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using SortaKinda.Configuration;
using SortaKinda.Core;
using SortaKinda.Extensions;
using SortaKinda.FilterRules;
using SortaKinda.OrderRules;

namespace SortaKinda.Classes;

internal sealed record ManagedItemData(
    bool IsArmor,
    bool IsWeapon,
    bool IsCollectable,
    bool IsDyeable,
    bool IsGearset,
    bool IsRepairable,
    bool IsUnique,
    bool IsUntradable,
    uint EquipLevel,
    uint ItemLevel,
    uint UiCategory,
    uint Rarity,
    uint SellPrice,
    IReadOnlySet<uint> IncludedJobs
);

internal sealed record InventorySortInput(
    InventoryType InventoryType,
    IReadOnlyList<ItemSnapshot> Slots,
    IReadOnlyList<RuleDefinition> Rules,
    Comparison<ItemSnapshot>? UnassignedComparison
);

internal sealed record InventorySortResult(InventoryType InventoryType, SortPlan Plan);

internal static unsafe class ManagedSortAdapter
{
    public static List<InventorySortInput> CaptureInputs(CharacterConfiguration characterConfiguration, SystemConfiguration systemConfiguration)
    {
        var ruleById = systemConfiguration.RuleSets.ToDictionary(rule => rule.RuleSetId);
        var relevantJobs = systemConfiguration.RuleSets
            .SelectMany(rule => rule.FilterRules.OfType<ClassJobFilter>())
            .SelectMany(filter => filter.ClassJobIds)
            .Distinct()
            .ToArray();
        var results = new List<InventorySortInput>();

        var groups = characterConfiguration.Inventories
            .Where(pair => System.AllowedInventories.Contains(pair.Key) && pair.Value.SlotSets.Count > 0)
            .GroupBy(pair => pair.Key.AdjustedInventoryType);

        foreach (var group in groups)
        {
            var inventoryType = group.Key;
            var sorter = inventoryType.InventorySorter;
            if (sorter is null) continue;

            var snapshots = new List<ItemSnapshot>();
            foreach (var (position, _) in sorter->Items.Index())
            {
                snapshots.Add(CaptureItem(inventoryType, position, relevantJobs));
            }

            var definitions = group
                .SelectMany(pair => pair.Value.SlotSets)
                .Where(set => set.RuleSetId != SlotSet.IgnoreSlotsId && ruleById.ContainsKey(set.RuleSetId))
                .GroupBy(set => set.RuleSetId)
                .Select(sets => CreateDefinition(sets, ruleById[sets.Key]))
                .ToArray();

            var unassignedComparison = systemConfiguration.EnableUnassignedOrdering
                ? CreateOrderingComparison([systemConfiguration.UnassignedSlotOrdering])
                : null;
            results.Add(new InventorySortInput(inventoryType, snapshots, definitions, unassignedComparison));
        }

        IPluginLog.Get().Debug($"Captured {results.Count} inventory sort input(s), {results.Sum(input => input.Rules.Count)} rule definition(s).");
        return results;
    }

    public static IReadOnlyList<ItemSnapshot> CaptureForValidation(InventoryType inventoryType, IReadOnlyList<ItemSnapshot> expected)
    {
        var snapshots = new List<ItemSnapshot>(expected.Count);
        for (var position = 0; position < expected.Count; position++)
        {
            snapshots.Add(CaptureIdentity(inventoryType, position));
        }
        return snapshots;
    }

    private static RuleDefinition CreateDefinition(IEnumerable<SlotSet> slotSets, RuleSet ruleSet)
    {
        var sets = slotSets.ToArray();
        var destinations = sets
            .SelectMany(set => set.SlotIndexes.Select(slot => set.InventoryType.GetAdjustedSlotIndex(slot)))
            .Distinct()
            .OrderBy(position => position)
            .ToArray();
        return new RuleDefinition(
            ruleSet.RuleSetId,
            sets.Max(set => set.Priority),
            destinations,
            ruleSet.ReverseFill,
            CreateMatcher(ruleSet),
            CreateOrderingComparison(ruleSet.OrderingRules)
        );
    }

    private static Func<ItemSnapshot, bool> CreateMatcher(RuleSet ruleSet)
    {
        var filters = ruleSet.FilterRules.Select(CreateFilter).ToArray();
        var requireAll = ruleSet.RequireAll;
        return item => filters.Length > 0 && (requireAll ? filters.All(filter => filter(item)) : filters.Any(filter => filter(item)));
    }

    private static Func<ItemSnapshot, bool> CreateFilter(FilteringRuleBase filter)
    {
        Func<ItemSnapshot, bool> evaluate = filter switch
        {
            Anything => _ => true,
            ArmorFilter => item => Data(item).IsArmor,
            ClassJobFilter classJob => BuildClassJobFilter(classJob.ClassJobIds.ToArray()),
            CollectableFilter => item => Data(item).IsCollectable,
            DyeableFilter => item => Data(item).IsDyeable,
            EquipLevelFilter level => item => Data(item).EquipLevel >= level.MinLevel && Data(item).EquipLevel <= level.MaxLevel,
            GearsetFilter => item => Data(item).IsGearset,
            HighQualityFilter => item => item.IsHighQuality,
            ItemIdFilter id => item => item.ItemId == id.ItemId,
            ItemLevelFilter level => item => Data(item).ItemLevel >= level.MinLevel && Data(item).ItemLevel <= level.MaxLevel,
            ItemUiCategoryFilter category => BuildCategoryFilter(category.ItemUiCategories.ToHashSet()),
            NameFilter name => BuildNameFilter(name.Names.ToArray()),
            RarityFilter rarity => BuildRarityFilter(rarity.Rarities.ToHashSet()),
            RepairableFilter => item => Data(item).IsRepairable,
            UniqueFilter => item => Data(item).IsUnique,
            UntradableFilter => item => Data(item).IsUntradable,
            VendorPriceFilter price => item => Data(item).SellPrice >= price.MinPrice && Data(item).SellPrice <= price.MaxPrice,
            WeaponFilter => item => Data(item).IsWeapon,
            _ => _ => false,
        };
        var isAllowed = filter.IsAllowed;
        return item => evaluate(item) == isAllowed;
    }

    private static Func<ItemSnapshot, bool> BuildClassJobFilter(uint[] jobs)
        => item => jobs.Any(job => Data(item).IncludedJobs.Contains(job));

    private static Func<ItemSnapshot, bool> BuildCategoryFilter(HashSet<uint> categories)
        => item => categories.Contains(Data(item).UiCategory);

    private static Func<ItemSnapshot, bool> BuildRarityFilter(HashSet<uint> rarities)
        => item => rarities.Contains(Data(item).Rarity);

    private static Func<ItemSnapshot, bool> BuildNameFilter(string[] patterns)
    {
        var regexes = patterns.Select(pattern =>
        {
            try
            {
                return new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            }
            catch (ArgumentException)
            {
                return null;
            }
        })
            .OfType<Regex>()
            .ToArray();
        return item => regexes.Any(regex => regex.IsMatch(item.Name));
    }

    private static Comparison<ItemSnapshot> CreateOrderingComparison(IReadOnlyList<OrderingRuleBase> orderings)
    {
        var comparisons = orderings.Select(CreateOrdering).ToArray();
        return (left, right) =>
        {
            foreach (var comparison in comparisons)
            {
                var result = comparison(left, right);
                if (result != 0) return result;
            }
            return 0;
        };
    }

    private static Comparison<ItemSnapshot> CreateOrdering(OrderingRuleBase ordering)
    {
        Comparison<ItemSnapshot> comparison = ordering switch
        {
            AlphabeticalOrdering => (left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase),
            EquipLevelOrdering => (left, right) => Data(right).EquipLevel.CompareTo(Data(left).EquipLevel),
            GearsetOrdering => (left, right) => Data(right).IsGearset.CompareTo(Data(left).IsGearset),
            ItemIdOrdering => (left, right) => right.ItemId.CompareTo(left.ItemId),
            ItemLevelOrdering => (left, right) => Data(right).ItemLevel.CompareTo(Data(left).ItemLevel),
            ItemUiCategoryOrdering => (left, right) => Data(left).UiCategory.CompareTo(Data(right).UiCategory),
            QualityOrdering => (left, right) => left.IsHighQuality.CompareTo(right.IsHighQuality),
            QuantityOrdering => (left, right) => left.Quantity.CompareTo(right.Quantity),
            RarityOrdering => (left, right) => Data(left).Rarity.CompareTo(Data(right).Rarity),
            SellPriceOrdering => (left, right) => Data(left).SellPrice.CompareTo(Data(right).SellPrice),
            _ => (_, _) => 0,
        };
        return ordering.IsReversed ? (left, right) => -comparison(left, right) : comparison;
    }

    private static ItemSnapshot CaptureIdentity(InventoryType inventoryType, int position)
    {
        var sorter = inventoryType.InventorySorter;
        if (sorter is null || position < 0 || position >= sorter->Items.LongCount)
            return new ItemSnapshot(position, 0, 0, false, string.Empty, -1, -1);

        var entry = sorter->Items[position].Value;
        var item = sorter->GetInventoryItem(position);
        if (entry is null || item is null) return new ItemSnapshot(position, 0, 0, false, string.Empty, -1, -1);
        return new ItemSnapshot(position, item->ItemId, (uint)Math.Max(0, item->Quantity), item->IsHighQuality(), item->Name.ToString(), entry->Page, entry->Slot);
    }

    private static ItemSnapshot CaptureItem(InventoryType inventoryType, int position, IReadOnlyList<uint> relevantJobs)
    {
        var identity = CaptureIdentity(inventoryType, position);
        if (identity.IsEmpty) return identity with { Data = EmptyData };

        var item = inventoryType.InventorySorter->GetInventoryItem(position);
        var includedJobs = relevantJobs.Where(job => item->IncludesJob(job)).ToHashSet();
        var data = new ManagedItemData(
            item->IsArmor,
            item->IsWeapon,
            ItemUtil.IsCollectible(item->ItemId),
            item->IsDyeable,
            item->IsGearsetItem,
            item->IsRepairable,
            item->IsUnique,
            item->IsUntradable,
            item->EquipLevel,
            item->ItemLevel,
            item->UiCategory.RowId,
            item->ItemRarity,
            item->SellPrice,
            includedJobs
        );
        return identity with { Data = data };
    }

    private static ManagedItemData Data(ItemSnapshot item)
        => item.Data as ManagedItemData ?? EmptyData;

    private static readonly ManagedItemData EmptyData = new(
        false, false, false, false, false, false, false, false,
        0, 0, 0, 0, 0, new HashSet<uint>()
    );
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace SortaKinda.Core;

public sealed record ItemSnapshot(
    int OriginalPosition,
    uint ItemId,
    uint Quantity,
    bool IsHighQuality,
    string Name,
    int SourcePage,
    int SourceSlot,
    object? Data = null
)
{
    public bool IsEmpty => ItemId == 0;
}

public sealed record RuleDefinition(
    Guid Id,
    int Priority,
    IReadOnlyList<int> DestinationPositions,
    bool ReverseFill,
    Func<ItemSnapshot, bool> Matches,
    Comparison<ItemSnapshot> Comparison
);

public sealed record SlotSwap(int LeftPosition, int RightPosition);

public sealed record SortPlan(
    IReadOnlyList<SlotSwap> Swaps,
    IReadOnlyList<ItemSnapshot> OriginalSlots,
    IReadOnlyList<ItemSnapshot> FinalSlots,
    string? Error = null
)
{
    public bool IsValid => Error is null;
}

/// <summary>
/// Builds a deterministic slot permutation using managed snapshots only.
/// </summary>
public static class InventorySortPlanner
{
    public static SortPlan Build(
        IReadOnlyList<ItemSnapshot> slots,
        IReadOnlyList<RuleDefinition> rules,
        Comparison<ItemSnapshot>? unassignedComparison = null
    )
    {
        if (slots.Select(slot => slot.OriginalPosition).Distinct().Count() != slots.Count)
        {
            return Invalid(slots, "Snapshot contains duplicate positions.");
        }

        var orderedSlots = slots.OrderBy(slot => slot.OriginalPosition).ToArray();
        if (orderedSlots.Where((slot, index) => slot.OriginalPosition != index).Any())
        {
            return Invalid(slots, "Snapshot positions must be contiguous and zero-based.");
        }

        var allDestinations = rules.SelectMany(rule => rule.DestinationPositions).ToArray();
        if (allDestinations.Any(position => position < 0 || position >= orderedSlots.Length))
        {
            return Invalid(slots, "A rule references a slot outside the inventory.");
        }

        if (allDestinations.Distinct().Count() != allDestinations.Length)
        {
            return Invalid(slots, "Multiple rules reference the same destination slot.");
        }

        var current = orderedSlots.ToArray();
        var positionByOrigin = current.ToDictionary(item => item.OriginalPosition, item => item.OriginalPosition);
        var swaps = new List<SlotSwap>();
        var reserved = allDestinations.ToHashSet();
        var unassigned = Enumerable.Range(0, current.Length).Where(position => !reserved.Contains(position)).ToArray();
        var available = current.Where(item => !item.IsEmpty).ToList();

        foreach (var rule in rules.OrderByDescending(rule => rule.Priority))
        {
            var destinations = rule.ReverseFill
                ? rule.DestinationPositions.Reverse().ToArray()
                : rule.DestinationPositions.ToArray();
            var wanted = available
                .Where(rule.Matches)
                .OrderBy(item => item, Comparer<ItemSnapshot>.Create(Stable(rule.Comparison)))
                .Take(destinations.Length)
                .ToList();

            foreach (var item in wanted) available.Remove(item);

            for (var index = 0; index < destinations.Length; index++)
            {
                var destination = destinations[index];
                if (index < wanted.Count)
                {
                    SwapInto(destination, wanted[index], current, positionByOrigin, swaps);
                    continue;
                }

                if (current[destination].IsEmpty) continue;
                var emptyPosition = unassigned.FirstOrDefault(position => current[position].IsEmpty, -1);
                if (emptyPosition < 0)
                {
                    return new SortPlan(swaps, orderedSlots, current,
                        $"Rule {rule.Id} needs an unassigned empty slot before it can clear destination {destination}.");
                }

                Swap(destination, emptyPosition, current, positionByOrigin, swaps);
            }
        }

        if (unassignedComparison is not null)
        {
            var remaining = available
                .OrderBy(item => item, Comparer<ItemSnapshot>.Create(Stable(unassignedComparison)))
                .ToArray();

            for (var index = 0; index < unassigned.Length; index++)
            {
                var destination = unassigned[index];
                if (index >= remaining.Length) break;
                SwapInto(destination, remaining[index], current, positionByOrigin, swaps);
            }
        }

        return new SortPlan(swaps, orderedSlots, current);
    }

    public static bool MatchesSnapshot(IReadOnlyList<ItemSnapshot> expected, IReadOnlyList<ItemSnapshot> current)
    {
        if (expected.Count != current.Count) return false;
        for (var index = 0; index < expected.Count; index++)
        {
            var left = expected[index];
            var right = current[index];
            if (left.OriginalPosition != right.OriginalPosition
                || left.ItemId != right.ItemId
                || left.Quantity != right.Quantity
                || left.IsHighQuality != right.IsHighQuality
                || left.SourcePage != right.SourcePage
                || left.SourceSlot != right.SourceSlot)
            {
                return false;
            }
        }

        return true;
    }

    public static bool MatchesItemLayout(IReadOnlyList<ItemSnapshot> expected, IReadOnlyList<ItemSnapshot> current)
    {
        if (expected.Count != current.Count) return false;
        for (var index = 0; index < expected.Count; index++)
        {
            if (expected[index].ItemId != current[index].ItemId
                || expected[index].Quantity != current[index].Quantity
                || expected[index].IsHighQuality != current[index].IsHighQuality)
                return false;
        }

        return true;
    }

    private static Comparison<ItemSnapshot> Stable(Comparison<ItemSnapshot> comparison)
        => (left, right) =>
        {
            var result = comparison(left, right);
            if (result != 0) return result;
            result = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
            if (result != 0) return result;
            result = left.ItemId.CompareTo(right.ItemId);
            return result != 0 ? result : left.OriginalPosition.CompareTo(right.OriginalPosition);
        };

    private static void SwapInto(
        int destination,
        ItemSnapshot wanted,
        ItemSnapshot[] current,
        Dictionary<int, int> positionByOrigin,
        List<SlotSwap> swaps
    )
    {
        var source = positionByOrigin[wanted.OriginalPosition];
        if (source != destination) Swap(destination, source, current, positionByOrigin, swaps);
    }

    private static void Swap(
        int left,
        int right,
        ItemSnapshot[] current,
        Dictionary<int, int> positionByOrigin,
        List<SlotSwap> swaps
    )
    {
        if (left == right) return;
        (current[left], current[right]) = (current[right], current[left]);
        positionByOrigin[current[left].OriginalPosition] = left;
        positionByOrigin[current[right].OriginalPosition] = right;
        swaps.Add(new SlotSwap(left, right));
    }

    private static SortPlan Invalid(IReadOnlyList<ItemSnapshot> slots, string error)
        => new([], slots, slots, error);
}

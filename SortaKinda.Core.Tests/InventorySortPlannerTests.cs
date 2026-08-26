using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SortaKinda.Core;

namespace SortaKinda.Core.Tests;

[TestClass]
public sealed class InventorySortPlannerTests
{
    [TestMethod]
    public void SpecificRuleOverridesEarlierBroadRule()
    {
        var broadId = Guid.NewGuid();
        var specificId = Guid.NewGuid();
        var slots = Slots(Item(0, 20, "Potion"), Item(1, 10, "Sword"), Empty(2), Empty(3));
        var rules = new[] {
            Rule(broadId, 0, [0, 1], _ => true),
            Rule(specificId, 1, [2], item => item.Name == "Sword"),
        };

        var plan = InventorySortPlanner.Build(slots, rules);

        Assert.IsTrue(plan.IsValid, plan.Error);
        Assert.AreEqual("Sword", plan.FinalSlots[2].Name);
        Assert.AreEqual("Potion", plan.FinalSlots[0].Name);
    }

    [TestMethod]
    public void MultiLevelComparisonUsesStableFallback()
    {
        var slots = Slots(Item(0, 30, "B"), Item(1, 20, "A"), Item(2, 10, "A"));
        var rule = Rule(Guid.NewGuid(), 0, [0, 1, 2], _ => true, (_, _) => 0);

        var plan = InventorySortPlanner.Build(slots, [rule]);

        CollectionAssert.AreEqual(new uint[] { 10, 20, 30 }, plan.FinalSlots.Select(item => item.ItemId).ToArray());
    }

    [TestMethod]
    public void ReverseFillUsesReverseDestinationOrder()
    {
        var slots = Slots(Item(0, 10, "A"), Item(1, 20, "B"), Empty(2));
        var rule = Rule(Guid.NewGuid(), 0, [1, 2], _ => true) with { ReverseFill = true };

        var plan = InventorySortPlanner.Build(slots, [rule]);

        Assert.AreEqual("A", plan.FinalSlots[2].Name);
        Assert.AreEqual("B", plan.FinalSlots[1].Name);
    }

    [TestMethod]
    public void ReportsInsufficientUnassignedSpaceWithoutThrowing()
    {
        var slots = Slots(Item(0, 10, "Wanted"), Item(1, 20, "Rejected"));
        var rule = Rule(Guid.NewGuid(), 0, [0, 1], item => item.Name == "Wanted");

        var plan = InventorySortPlanner.Build(slots, [rule]);

        Assert.IsFalse(plan.IsValid);
        StringAssert.Contains(plan.Error!, "empty slot");
    }

    [TestMethod]
    public void UnassignedOrderingMovesRemainingItems()
    {
        var slots = Slots(Item(0, 30, "C"), Empty(1), Item(2, 10, "A"), Item(3, 20, "B"));
        var rule = Rule(Guid.NewGuid(), 0, [0], item => item.Name == "C");

        var plan = InventorySortPlanner.Build(slots, [rule], (left, right) => string.CompareOrdinal(left.Name, right.Name));

        Assert.IsTrue(plan.IsValid, plan.Error);
        CollectionAssert.AreEqual(new[] { "C", "A", "B", string.Empty }, plan.FinalSlots.Select(item => item.Name).ToArray());
    }

    [TestMethod]
    public void ChangedSnapshotIsRejected()
    {
        var expected = Slots(Item(0, 10, "A"), Empty(1));
        var changed = Slots(Item(0, 10, "A") with { Quantity = 2 }, Empty(1));

        Assert.IsFalse(InventorySortPlanner.MatchesSnapshot(expected, changed));
    }

    [TestMethod]
    public void FinalLayoutMatchIgnoresOriginalPositionMetadata()
    {
        var expected = Slots(Item(0, 20, "A"), Item(1, 10, "B"));
        var current = Slots(Item(0, 20, "A") with { OriginalPosition = 1 }, Item(1, 10, "B") with { OriginalPosition = 0 });

        Assert.IsTrue(InventorySortPlanner.MatchesItemLayout(expected, current));
    }

    private static RuleDefinition Rule(
        Guid id,
        int priority,
        IReadOnlyList<int> destinations,
        Func<ItemSnapshot, bool> matches,
        Comparison<ItemSnapshot>? comparison = null
    ) => new(id, priority, destinations, false, matches, comparison ?? ((left, right) => left.ItemId.CompareTo(right.ItemId)));

    private static List<ItemSnapshot> Slots(params ItemSnapshot[] items) => items.ToList();

    private static ItemSnapshot Item(int position, uint id, string name)
        => new(position, id, 1, false, name, 0, position);

    private static ItemSnapshot Empty(int position)
        => new(position, 0, 0, false, string.Empty, 0, position);
}

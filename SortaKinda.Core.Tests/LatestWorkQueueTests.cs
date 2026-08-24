using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SortaKinda.Core;

namespace SortaKinda.Core.Tests;

[TestClass]
public sealed class LatestWorkQueueTests
{
    [TestMethod]
    public async Task BurstKeepsActiveAndNewestPendingOperation()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var values = new List<int>();
        var queue = new LatestWorkQueue();
        queue.Enqueue(async () =>
        {
            values.Add(0);
            started.SetResult();
            await gate.Task;
        });
        await started.Task;

        for (var value = 1; value <= 100; value++)
        {
            var captured = value;
            queue.Enqueue(() =>
            {
                values.Add(captured);
                return Task.CompletedTask;
            });
        }

        gate.SetResult();
        await queue.WhenIdle;
        CollectionAssert.AreEqual(new[] { 0, 100 }, values);
    }

    [TestMethod]
    public async Task FailureDoesNotDiscardNewestPendingOperation()
    {
        Exception? reported = null;
        var values = new List<int>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new LatestWorkQueue(exception => reported = exception);
        queue.Enqueue(async () =>
        {
            started.SetResult();
            await gate.Task;
            throw new InvalidOperationException("write failed");
        });
        await started.Task;
        queue.Enqueue(() =>
        {
            values.Add(2);
            return Task.CompletedTask;
        });

        gate.SetResult();
        await queue.WhenIdle;
        Assert.IsInstanceOfType(reported, typeof(InvalidOperationException));
        CollectionAssert.AreEqual(new[] { 2 }, values);
    }
}

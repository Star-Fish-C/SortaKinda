using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SortaKinda.Core.Tests;

[TestClass]
public sealed class SortRequestCoalescerTests
{
    [TestMethod]
    public void OneHundredRequestsBecomeCurrentRunAndOneFollowUp()
    {
        using var coalescer = new SortRequestCoalescer();
        Assert.IsTrue(coalescer.TryRequest());
        for (var index = 1; index < 100; index++) Assert.IsFalse(coalescer.TryRequest());
        Assert.IsTrue(coalescer.Complete());
        Assert.IsFalse(coalescer.Complete());
    }

    [TestMethod]
    public void CancelPendingDoesNotCreateAFollowUpRun()
    {
        using var coalescer = new SortRequestCoalescer();
        Assert.IsTrue(coalescer.TryRequest());
        Assert.IsFalse(coalescer.TryRequest());
        coalescer.CancelPending();
        Assert.IsFalse(coalescer.Complete());
    }

    [TestMethod]
    public void NewRequestStartsAfterCompletedRun()
    {
        using var coalescer = new SortRequestCoalescer();
        Assert.IsTrue(coalescer.TryRequest());
        Assert.IsFalse(coalescer.Complete());
        Assert.IsTrue(coalescer.TryRequest());
    }

    [TestMethod]
    public void DisposeRejectsRequestsAndDropsPendingRun()
    {
        var coalescer = new SortRequestCoalescer();
        Assert.IsTrue(coalescer.TryRequest());
        Assert.IsFalse(coalescer.TryRequest());
        coalescer.Dispose();
        Assert.IsFalse(coalescer.TryRequest());
        Assert.IsFalse(coalescer.Complete());
    }

    [TestMethod]
    public void ConcurrentBurstStillStartsOnlyOneCurrentRun()
    {
        using var coalescer = new SortRequestCoalescer();
        var started = 0;
        Parallel.For(0, 100, _ =>
        {
            if (coalescer.TryRequest()) Interlocked.Increment(ref started);
        });
        Assert.AreEqual(1, started);
        Assert.IsTrue(coalescer.Complete());
        Assert.IsFalse(coalescer.Complete());
    }
}

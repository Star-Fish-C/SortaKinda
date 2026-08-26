using System;
using System.Threading.Tasks;

namespace SortaKinda.Core;

/// <summary>Keeps the active operation and replaces any pending operation with the newest request.</summary>
public sealed class LatestWorkQueue
{
    private readonly object gate = new();
    private readonly Action<Exception>? onError;
    private Func<Task>? pending;
    private bool running;
    private Task worker = Task.CompletedTask;

    public LatestWorkQueue(Action<Exception>? onError = null)
    {
        this.onError = onError;
    }

    public Task WhenIdle
    {
        get
        {
            lock (gate) return worker;
        }
    }

    public bool IsIdle
    {
        get
        {
            lock (gate) return !running && pending is null;
        }
    }

    public void Enqueue(Func<Task> operation)
    {
        lock (gate)
        {
            pending = operation;
            if (running) return;
            running = true;
            worker = Task.Run(ProcessAsync);
        }
    }

    private async Task ProcessAsync()
    {
        while (true)
        {
            Func<Task>? operation;
            lock (gate)
            {
                operation = pending;
                pending = null;
                if (operation is null)
                {
                    running = false;
                    return;
                }
            }

            try
            {
                await operation().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                onError?.Invoke(exception);
            }
        }
    }
}

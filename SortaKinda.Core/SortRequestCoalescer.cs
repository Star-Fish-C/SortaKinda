namespace SortaKinda.Core;

/// <summary>Collapses any number of requests into one active run and at most one follow-up run.</summary>
public sealed class SortRequestCoalescer : IDisposable
{
    private readonly object gate = new();
    private bool running;
    private bool pending;
    private bool disposed;

    public bool IsDisposed
    {
        get { lock (gate) return disposed; }
    }

    public bool TryRequest()
    {
        lock (gate)
        {
            if (disposed) return false;
            if (running)
            {
                pending = true;
                return false;
            }
            running = true;
            return true;
        }
    }

    public bool Complete()
    {
        lock (gate)
        {
            if (disposed)
            {
                running = false;
                pending = false;
                return false;
            }
            if (pending)
            {
                pending = false;
                return true;
            }
            running = false;
            return false;
        }
    }

    /// <summary>Discards a pending follow-up request while allowing the active request to finish.</summary>
    public void CancelPending()
    {
        lock (gate) pending = false;
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            pending = false;
        }
    }
}

using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>Admits pathfinding work in urgency order instead of first-come-first-served.</summary>
public static class PathScheduler
{
    private const int MaxConcurrent = 10;

    private sealed class Waiter
    {
        public float Priority;
        public TaskCompletionSource<bool> Completion;
    }

    private static readonly List<Waiter> Waiters = new List<Waiter>();
    private static int _active;

    public static Task Acquire(float priority)
    {
        if (_active < MaxConcurrent)
        {
            _active++;
            return Task.CompletedTask;
        }

        Waiter waiter = new Waiter
        {
            Priority = priority,
            Completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously)
        };
        int index = Waiters.FindIndex(w => w.Priority < priority); // descending, FIFO on ties
        if (index < 0) Waiters.Add(waiter);
        else Waiters.Insert(index, waiter);
        return waiter.Completion.Task;
    }

    public static void Release()
    {
        if (Waiters.Count == 0)
        {
            _active--;
            return;
        }

        Waiter next = Waiters[0];
        Waiters.RemoveAt(0);
        next.Completion.SetResult(true);
    }
}

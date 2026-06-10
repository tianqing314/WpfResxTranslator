using System;
using System.Collections.Concurrent;
using System.Threading;

namespace WpfResxTranslator.Helpers;

public static class DebounceHelper
{
    private static readonly ConcurrentDictionary<string, System.Threading.Timer> Timers = new();

    public static void Debounce(string key, int delayMs, Action action)
    {
        Timers.AddOrUpdate(key,
            _ => new System.Threading.Timer(_ => action(), null, delayMs, Timeout.Infinite),
            (_, oldTimer) =>
            {
                oldTimer.Dispose();
                return new System.Threading.Timer(_ => action(), null, delayMs, Timeout.Infinite);
            });
    }
}

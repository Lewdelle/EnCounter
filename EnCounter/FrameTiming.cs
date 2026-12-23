using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;

namespace EnCounter;

public sealed class FrameTiming(IPluginLog log, string name, TimeSpan window, Func<bool> logEnabled)
{
    private static readonly TimeSpan LogInterval = TimeSpan.FromSeconds(10);

    private readonly Queue<(DateTime At, double Ms)> samples = new();
    private double logTotal;
    private double logMax;
    private int logCount;
    private DateTime nextLog = DateTime.UtcNow + LogInterval;

    public void Add(TimeSpan elapsed)
    {
        var now = DateTime.UtcNow;
        var ms = elapsed.TotalMilliseconds;

        samples.Enqueue((now, ms));
        while (samples.Count > 0 && now - samples.Peek().At > window)
            samples.Dequeue();

        logTotal += ms;
        logCount++;
        logMax = Math.Max(logMax, ms);

        if (now < nextLog)
            return;

        if (logEnabled())
        {
            log.Information("{Name}: avg {Average:0.000} ms, max {Max:0.000} ms over {Count} samples.",
                name, logTotal / logCount, logMax, logCount);
        }

        logTotal = 0;
        logMax = 0;
        logCount = 0;
        nextLog = now + LogInterval;
    }

    public string Summary()
    {
        if (samples.Count == 0)
            return Loc.T($"{name}: no data yet", $"{name}: noch keine Daten");

        var total = 0.0;
        var max = 0.0;
        foreach (var (_, ms) in samples)
        {
            total += ms;
            max = Math.Max(max, ms);
        }

        return Loc.T($"{name}: avg {total / samples.Count:0.000} ms, max {max:0.000} ms", $"{name}: Mittel {total / samples.Count:0.000} ms, max {max:0.000} ms");
    }
}

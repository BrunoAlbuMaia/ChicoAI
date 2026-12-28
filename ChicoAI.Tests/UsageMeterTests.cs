using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class UsageMeterTests
{
    [Fact]
    public void Measure_ReturnsPlausibleValues()
    {
        var usageMeter = new UsageMeter();

        ChicoUsage first = usageMeter.Measure();
        Thread.Sleep(50);
        ChicoUsage second = usageMeter.Measure();

        Assert.True(first.MemoryInMegabytes > 0);
        Assert.True(second.MemoryInMegabytes > 0);
        Assert.True(second.ProcessorPercent >= 0);
        Assert.True(double.IsFinite(second.ProcessorPercent));
        Assert.True(second.Uptime >= TimeSpan.Zero);
    }
}

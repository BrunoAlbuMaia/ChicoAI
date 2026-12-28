using System.Diagnostics;
using System.Runtime.InteropServices;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Pergunta ao Windows o consumo do processo do Chico.</summary>
public sealed class UsageMeter : IUsageMeter
{
    private const double BytesPerMegabyte = 1024 * 1024;

    private long _previousTimestamp = Stopwatch.GetTimestamp();
    private TimeSpan _previousCpuTime = Environment.CpuUsage.TotalTime;

    public ChicoUsage Measure()
    {
        using Process process = Process.GetCurrentProcess();

        long timestamp = Stopwatch.GetTimestamp();
        TimeSpan cpuTime = Environment.CpuUsage.TotalTime;
        TimeSpan elapsed = Stopwatch.GetElapsedTime(_previousTimestamp, timestamp);

        double percent = elapsed > TimeSpan.Zero
            ? (cpuTime - _previousCpuTime) / elapsed / Environment.ProcessorCount * 100
            : 0;

        _previousTimestamp = timestamp;
        _previousCpuTime = cpuTime;

        return new ChicoUsage(
            ReadMemory(process) / BytesPerMegabyte,
            percent,
            DateTime.Now - process.StartTime);
    }

    private static double ReadMemory(Process process)
    {
        var counters = new MemoryCounters { Size = (uint)Marshal.SizeOf<MemoryCounters>() };

        // É o mesmo número do Gerenciador de Tarefas. Windows antigos não o informam.
        return GetProcessMemoryInfo(process.Handle, ref counters, counters.Size)
            ? counters.PrivateWorkingSet
            : process.PrivateMemorySize64;
    }

    [DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")]
    private static extern bool GetProcessMemoryInfo(nint process, ref MemoryCounters counters, uint size);

    /// <summary>PROCESS_MEMORY_COUNTERS_EX2 do Windows. Só um campo interessa aqui.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryCounters
    {
        public uint Size;
        public uint PageFaults;
        public nuint PeakWorkingSet;
        public nuint WorkingSet;
        public nuint PeakPagedPool;
        public nuint PagedPool;
        public nuint PeakNonPagedPool;
        public nuint NonPagedPool;
        public nuint PagefileUsage;
        public nuint PeakPagefileUsage;
        public nuint PrivateUsage;
        public nuint PrivateWorkingSet;
        public ulong SharedCommitUsage;
    }
}

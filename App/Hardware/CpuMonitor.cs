using System.Diagnostics;
using System.Management;
using LibreHardwareMonitor.Hardware;

namespace BHelper.App.Hardware;

public sealed class CpuMonitor : PollingMonitorBase
{
    // CPU temperature jumps several degrees within a second under load, so Temp is the average
    // of the last TempSampleCount readings, taken SampleIntervalMs apart.
    private const int SampleIntervalMs = 1000;
    private const int TempSampleCount = 5;

    private readonly object _sync = new();
    private readonly Queue<float> _tempSamples = new();
    private PerformanceCounter? _usageCounter;

    public CpuMonitor()
        : base(SampleIntervalMs)
    {
    }

    public float Usage { get; private set; }
    public float Temp { get; private set; }
    public float CurrentTemp { get; private set; }
    public float FreqGhz { get; private set; }

    public new void Start()
    {
        _usageCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
        _usageCounter.NextValue();
        base.Start();
    }

    public new void Stop()
    {
        base.Stop();
        _usageCounter?.Dispose();
        _usageCounter = null;
    }

    public new void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }

    protected override void Refresh()
    {
        var usage = _usageCounter?.NextValue() ?? 0f;
        var temp = ReadCpuTemperature();

        lock (_sync)
        {
            Usage = usage;
            AddTempSample(temp);
        }
    }

    // A failed reading (0) drops the history, so an old average is never shown as current.
    private void AddTempSample(float temp)
    {
        CurrentTemp = temp;

        if (temp <= 0f)
            _tempSamples.Clear();
        else
            _tempSamples.Enqueue(temp);

        while (_tempSamples.Count > TempSampleCount)
            _tempSamples.Dequeue();

        Temp = _tempSamples.Count > 0 ? _tempSamples.Average() : 0f;
    }

    private static float ReadCpuTemperature()
    {
        var computer = HardwareMonitorHost.Computer;
        if (computer is null)
            return 0f;

        var fromLhm = SensorReader.BestCpuTemperature(computer);
        if (fromLhm is > 0f)
            return fromLhm.Value;

        return ReadCpuTemperatureFromWmi();
    }

    private static float ReadCpuTemperatureFromWmi()
    {
        float result = 0f;

        WmiHelper.TryExecute("ThermalZone", () =>
        {
            var scope = new ManagementScope(@"root\WMI");
            scope.Connect();

            using var searcher = new ManagementObjectSearcher(scope,
                new ObjectQuery("SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"));

            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                if (obj["CurrentTemperature"] is not ushort raw)
                    continue;

                var celsius = (raw - 2732) / 10f;
                if (celsius is > 0f and < 150f)
                {
                    result = celsius;
                    return true;
                }
            }

            return true;
        });

        return result;
    }
}

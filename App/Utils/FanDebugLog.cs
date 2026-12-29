using BHelper.App.Power;

namespace BHelper.App.Utils;

// Dev builds only: one CSV line per fan reading, to check whether a fan cap holds. One file per run.
public static class FanDebugLog
{
    private static readonly object Sync = new();
    private static string? _filePath;

    public static void Start(string dataDirectory)
    {
        try
        {
            var logDirectory = Path.Combine(dataDirectory, "logs");
            Directory.CreateDirectory(logDirectory);
            var path = Path.Combine(logDirectory, $"fans_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            File.WriteAllText(path,
                "time,mode,cap_cpu_gpu,cap_sys,cpu_fan,gpu_fan,sys_fan,cpu_temp,gpu_temp" + Environment.NewLine);
            _filePath = path;
        }
        catch
        {
            // Logging must never stop the app from starting.
        }
    }

    // Speeds and caps are in RPM. A cap of 0 means the fan limit is off.
    public static void Write(
        PowerModeKind mode, int capCpuGpu, int capSys, int cpuFan, int gpuFan, int sysFan, float cpuTemp, float gpuTemp)
    {
        var path = _filePath;
        if (path is null)
            return;

        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss},{mode},{capCpuGpu},{capSys},"
                       + $"{cpuFan},{gpuFan},{sysFan},{cpuTemp:0},{gpuTemp:0}";
            lock (Sync)
            {
                File.AppendAllText(path, line + Environment.NewLine);
            }
        }
        catch
        {
            // The file may be open elsewhere: drop this line.
        }
    }
}

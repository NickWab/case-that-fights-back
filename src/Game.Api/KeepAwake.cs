using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Game.Api;

/// <summary>
/// Stops the computer going to sleep while the game runs, so a phone can still reach it. The screen may still
/// switch off. Nothing is changed in the system's settings, and it ends with the game.
/// </summary>
public sealed partial class KeepAwake : IDisposable
{
    private readonly ManualResetEventSlim over = new();
    private Process? helper;

    public static KeepAwake Start()
    {
        var awake = new KeepAwake();
        if (OperatingSystem.IsWindows())
        {
            // Windows ties the request to the thread that made it, so one thread is kept for this alone.
            new Thread(() =>
            {
                _ = SetThreadExecutionState(Continuous | SystemRequired);
                awake.over.Wait();
                _ = SetThreadExecutionState(Continuous);
            }) { IsBackground = true, Name = "Keep awake" }.Start();
        }
        else if (OperatingSystem.IsMacOS())
        {
            try { awake.helper = Process.Start("caffeinate", ["-i", "-w", Environment.ProcessId.ToString()]); }
            catch (Win32Exception) { /* The game still works; the Mac may just go to sleep. */ }
        }
        return awake;
    }

    public void Dispose()
    {
        over.Set();
        helper?.Dispose();
    }

    private const uint Continuous = 0x80000000;
    private const uint SystemRequired = 0x00000001;

    [LibraryImport("kernel32.dll")]
    private static partial uint SetThreadExecutionState(uint flags);
}

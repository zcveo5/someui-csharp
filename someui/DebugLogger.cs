using System;
using System.IO;
using System.Text;
using someui.Widget;

namespace someui;

public static class DebugLogger
{
    public static bool Enabled = false;
    public static bool EnabledHover = false;
    
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static readonly string DebugDataPath = Path.Combine(Home, ".someui", "Debug", $"Session{DateTime.Now:yyyy-MM-dd-ss}");
    private static FileStream? _wdgCreateLog;
        
    public static void Initialize()
    {
        if (!Directory.Exists(DebugDataPath)) 
            Directory.CreateDirectory(DebugDataPath);
        Enabled = true;
        _wdgCreateLog = File.Open(Path.Combine(DebugDataPath, "WidgetCreationLogs.log"), FileMode.OpenOrCreate);
    }
    
    public static void LogWidgetCreation(BaseWidget wdg)
    {
        _wdgCreateLog?.Write(Encoding.UTF8.GetBytes(
            $"=== Widget {wdg.Name} ({wdg.Id}) ===\n" +
            $"=== Call Stack ===\n" +
            Environment.StackTrace +
            "===\n")); 
        _wdgCreateLog?.Flush();
    }

    public static void Dispose()
    {
        _wdgCreateLog?.Close();
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"!!! Someui debug session saved at {DebugDataPath} !!!");
        Console.ForegroundColor = ConsoleColor.White;
    }
}
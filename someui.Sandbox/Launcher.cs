using System.Diagnostics;

namespace someui.Sandbox;

public class RestartLauncherException : Exception;
public static class Launcher
{
    public static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Configuration not specified");
            return;
        }
        
        Console.WriteLine($"Start [{string.Join(", ", args)}]");
        
        var test = args[0];
        
        switch (test)
        {
            default:
                Console.WriteLine($"Unknown config: {test}");
                return;
        }
    }
}
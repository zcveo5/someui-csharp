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
            case "Program":
                Program.Main0();
                break;
            case "Program1":
                Program1.Main1(args);
                break;
            case "Test":
                Program2.Main2(args);
                break;
            case "test2":
                Test2.Main3(args);
                break;
            case "uiserver":
                UiServerProgram.Main3(args);
                break;
            default:
                Console.WriteLine($"Unknown config: {test}");
                return;
        }
    }
}
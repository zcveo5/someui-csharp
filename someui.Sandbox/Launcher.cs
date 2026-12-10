namespace someui.Sandbox;

public static class Launcher
{
    public static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Configuration not specified");
            return;
        }
        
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
            default:
                Console.WriteLine($"Unknown config: {test}");
                return;
        }
    }
}
using Silk.NET.Windowing;

namespace someui.Backend.GLFW.CPUBlitters;

public static class CpuBlitter
{
    public static void Present(IWindow oldWindow, nint buf, int width, int height)
    {
        if (OperatingSystem.IsWindows())
            WinCpuBlitter.Present(oldWindow, buf, width, height);
        else if (OperatingSystem.IsMacOS())
            MacCpuBlitter.Present(oldWindow, buf, width, height);
        else
            Console.WriteLine("[CPUBLITWARN] Not found native cpublit");
    }
}
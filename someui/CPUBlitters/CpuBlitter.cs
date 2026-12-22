namespace someui.CPUBlitters;

public static class CpuBlitter
{
    public static void Present(SilkWindow oldWindow, nint buf, int width, int height)
    {
        #if WINDOWS
        WinCpuBlitter.Present(oldWindow.GetWindow(), buf, width, height);
        #elif MACOS
        MacCpuBlitter.Present(oldWindow.GetWindow(), buf, width, height);
        #endif
    }
}
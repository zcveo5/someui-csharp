using someui;
using someui.Backend.GLFW;
#if SYS_MAC
using someui.Backend.Macos;
#endif
    

namespace someui.Lib;

public static class Platform
{
    public static IWindowingApp App
    {
        get
        {
            #if SYS_MAC
            if (OperatingSystem.IsMacOS())
                return new MacWindowingApp();
            #endif
            return new GlfwWindowingApp();
        }
    }
}
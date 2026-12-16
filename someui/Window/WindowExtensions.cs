using Silk.NET.Windowing;
using someui.CrossPlatformHeaderless;

namespace someui;

public static class WindowExtensions
{
    public static void EnableFrameless(this Window window)
    {
        if (window.NativeHeaderless != null) return;

#if WINDOWS
        var bridge = new Win32Headerless(window.GetWindow(), null);
        window.NativeHeaderless = bridge;  
#endif
    }

    public static void SetMaximizeButton(this Window window, BaseWidget? wdg = null) => 
        window.NativeHeaderless?.SetMaximizeWidget(wdg);
    
    public static void SetHeaderWidget(this Window window, BaseWidget? wdg = null) => 
        window.NativeHeaderless?.SetHeaderWidget(wdg);
    
    
}
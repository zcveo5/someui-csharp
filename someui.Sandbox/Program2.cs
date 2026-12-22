using SkiaSharp;

using System;
using System.Collections.Generic;
using Silk.NET.Input;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.CrossPlatformHeaderless;
using someui.Sandbox;

namespace someui;

public static class Program2
{
    private static Progressbar pb;
    private static WindowCreateResult wnd;
    
    public static void Main2(string[] args)
    {
        wnd = SilkWindow.MakeWithRootWidget();
        var dbg = new WindowDebugBehavior();
        var bhv = new WindowHeaderlessBehaviour();
        wnd.Window.AddBehavior(bhv);
        wnd.Window.AddBehavior(dbg);
        
        //wnd.Window.AddBehavior(new WindowDebugBehavior());
        wnd.Widget.CreateButton("Arrange", () =>
        {
            if (bhv.NativeHeaderless is MacHeaderless macHeaderless)
                macHeaderless.PositionTrafficLights(5, macHeaderless.GetTitlebarHeight(), 20);
        });
        
        wnd.Window.Run();
    }
}
using System.IO.Compression;
using someui;

namespace someui.Sandbox;


public static class Program1
{
    public static void Main1(string[] args)
    {
        var wnd = Window.MakeWithRootWidget();
        wnd.Window.AddBehavior(new WindowDebugBehavior());
        wnd.Window.Run();
    }
}
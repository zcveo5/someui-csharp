using SkiaSharp;

using System;
using System.Collections.Generic;
using Silk.NET.Input;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.Sandbox;

namespace someui;

public static class Program2
{
    private static Progressbar pb;
    private static WindowCreateResult wnd;
    
    public static void Main2(string[] args)
    {
        var temp = Window.MakeWithRootWidget("Main Window", 400, 300);
        var (window, root) = (temp.Window, temp.Widget);
        root.Clickable = true;
        root.MouseEvents.OnRightButtonRelease += (x, y) =>
        {
            window.ContextMenu?.Show(x, y, [
                new ContextMenuItem("Пункт 1", () => Console.WriteLine("1")),
                new ContextMenuItem("Пункт 2", () => Console.WriteLine("2")),
                new ContextMenuItem("", IsSeparator: true),
                new ContextMenuItem("Пункт 3", () => Console.WriteLine("3")),
                new ContextMenuItem("Пункт 4", () => Console.WriteLine("4")),
                new ContextMenuItem("Пункт 5", () => Console.WriteLine("5")),
                new ContextMenuItem("Очень длинный пункт меню, выходящий за окно", () => Console.WriteLine("Long"))
            ]);
        };

        window.Run();
    }
}
using System.IO.Compression;
using someui;
using someui.Widget;

namespace someui.Sandbox;


public static class Program1
{
    private static SceneWidget root;
    
    private static void ReloadWidgets(int c)
    {
        foreach (var wdg in new List<BaseWidget>(root.Children).Where((w) => w.Tags.Contains("Temp")))
            wdg.Dispose();

        for (int i = 0; i < c; i++)
        {
            root.CreateLabel($"Test: {i}").Tags.Add("Temp");
        }
    }
    
    public static void Main1(string[] args)
    {
        var wnd = SilkWindow.MakeWithRootWidget();
        wnd.Window.BgColor = 0;
        wnd.Window.AddBehavior(new WindowDebugBehavior());

        var lbl = wnd.Widget.CreateLabel("0");

        var btns = wnd.Widget.CreateContainer();
        btns.ChildrenPlacementConfig.ChildDirection = Direction.Row;

        var val = 0;

        btns.CreateButton("-", () =>
        {
            val--;
            lbl.Text = $"{val * 100}";
        });
        btns.CreateButton("+", () =>
        {
            val++;
            lbl.Text = $"{val * 100}";
        });
        
        wnd.Widget.CreateButton("Reload", () => ReloadWidgets(val * 100));
        
        root = wnd.Widget.CreateContainer();
        root.Scrollable = true;
        
        wnd.Window.Run();
    }
}
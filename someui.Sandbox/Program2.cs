using SkiaSharp;

namespace someui.Sandbox;

public static class Program2
{
    private static Progressbar pb;
    private static WindowCreateResult wnd;
    
    public static void Download()
    {
        pb.Value += 0.05f;
        if (pb.Value >= 0.99f) return;
        wnd.Window.CallAfter(Download, 0.1f);
    }
    
    public static void Main2(string[] args)
    {
        wnd = Window.MakeWithRootWidget();
        //wnd.Window.AddBehavior(new WindowDebugBehavior());
        wnd.Window.BgColor = SKColors.Black;
        wnd.Window.Propagate = false;

        var notes = new Notifications(wnd.Widget);

        var cnt = new Container(notes);
        var lbl = new Label(cnt, "test");
        lbl.Place(PlacementConfig.Auto);
        pb = new Progressbar(cnt);
        pb.Place(PlacementConfig.Auto);
        
        notes.NotifyWidget(cnt, timeout:-1f);

        var btn = new Container(wnd.Widget);
        btn.Place(PlacementConfig.HalfParentHeight(0.5f));
        
        //Console.WriteLine($"{btn.AbsoluteClipRect} {btn.CurrentSizeHint()}");
        
        var button = new Button(btn, "Load", Download);
        button.Place(PlacementConfig.Auto);
        var button1 = new Button(btn, "Reset", () => pb.Value = 0f);
        button1.Place(PlacementConfig.Auto);
        
        wnd.Window.Run();
    }
}
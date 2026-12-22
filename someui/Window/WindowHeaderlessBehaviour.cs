using System.Numerics;
using SkiaSharp;
using someui.Widget.Widgets;
using someui.CrossPlatformHeaderless;

namespace someui;

public class WindowHeaderlessBehaviour : WindowBehavior
{
    public NativeHeaderless? NativeHeaderless;
    public bool Available { get; private set; }

    private bool Enabled
    {
        get;
        set
        {
            field = value;
            if (value)
                NativeHeaderless?.Enable();
            else
                NativeHeaderless?.Disable();
        }
    }
    
    public override void OnAttach(SilkWindow window)
    {
        NativeHeaderless? bridge = null;
        if (OperatingSystem.IsWindows())
            bridge = new Win32Headerless(window.GetWindow());
        else if (OperatingSystem.IsMacOS())
            bridge = new MacHeaderless(window.GetWindow());

        Available = bridge is not null;
        Console.WriteLine($"{window}: Headerless {Available} {bridge}");
        if (!Available) return;
        NativeHeaderless = bridge;
        
        Enabled = true;
        AddUi(window);
    }

    private void AddUi(SilkWindow window)
    {
        if (NativeHeaderless == null) return;
        
        var newRoot = new SceneWidget(null, window) {Name = "HeaderlessNewRoot"};
        var header = new Container(newRoot);
        var pc = PlacementConfig.Auto;
        pc.Width = PlacementValue.Relative(1f);
        header.Place(pc);
        var oldRoot = window.RootWidget;
        oldRoot.SceneOrder = header.SceneOrder + 1;
        window.RootWidget = newRoot;
        oldRoot.SetParent(newRoot);
        oldRoot.Place(PlacementConfig.Fill(1f, 1f));

        header.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        var drag = new DragBehaviour();
        header.AddBehavior(drag);
        drag.OnDragStart += (x, y) =>
        {
            Console.WriteLine($"{x} {y} {NativeHeaderless}");
            NativeHeaderless?.StartWindowDrag();
        };
        DateTime lastClick = DateTime.UnixEpoch;
        header.MouseEvents.OnLeftButtonRelease += (x, y) =>
        {
            var now = DateTime.UtcNow;
            
            Console.WriteLine($"{(now - lastClick).TotalMilliseconds} < 250");
            
            if ((now - lastClick).TotalMilliseconds < 250)
                NativeHeaderless?.HandleHeaderDoubleClick();
            
            lastClick = now;
        };

        var buttonsRepresent = new Container(header, SKColors.Red);
        buttonsRepresent.CurrentSizeHint = () => NativeHeaderless.GetSystemButtonsSize();
        buttonsRepresent.Place(PlacementConfig.Auto);
    }
}
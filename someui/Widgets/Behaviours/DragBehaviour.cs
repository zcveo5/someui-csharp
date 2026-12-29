using System.Numerics;

namespace someui.Widgets.Behaviours;

public enum DragMode : int
{
    Global = 0,
    Delta = 1
}

public class DragBehaviour : WidgetBehavior
{
    public event Action<float, float>? OnDragStart;
    public event Action<float, float>? OnDragEnd;
    public event Action<float, float>? OnDrag;

    public DragMode Mode;
    
    public override void OnAttach(BaseWidget widget)
    {
        float startX = 0, startY = 0; // в глобальных координатах
        var dragging = false;
        
        widget.OnClick += e =>
        {
            var x = e.Position.X;
            var y = e.Position.Y;
            
            startX = x;
            startY = y;
            widget.RealWindow?.OnMouseMove += ProcessHover; 
            //Console.WriteLine($"Drag start? {startX} {startY}");
        };

        widget.OnClick += ProcessRelease;

        widget.RealWindow?.OnClick += e =>
        {
            if (e is { Button: 0, IsPress: false })
                ProcessRelease(e);
        };
        
        return;

        void ProcessRelease(ClickEvent e)
        {
            var x = e.Position.X;
            var y = e.Position.Y;
            
            // Всегда отписываемся от глобального движения, даже если драг не начался
            widget.RealWindow?.OnMouseMove -= ProcessHover;

            if (!dragging) return;
            dragging = false;
            OnDragEnd?.Invoke(x, y);
            //Console.WriteLine($"Drag release {x} {y}");
        }

        void ProcessHover(Vector2 vec)
        {
            float x = vec.X, y = vec.Y;
            
            if (!widget.HeldNow)
            {
                //Console.WriteLine("Release hover not held now");
                ProcessRelease(new ClickEvent(vec, MouseButton.Left, false));
                return;
            }

            var deltaX = x - startX;
            var deltaY = y - startY;
            
            //Console.WriteLine($"HVR: {deltaX} {deltaY}");

            if (!dragging)
            {
                if (Math.Abs(deltaX) > 2 || Math.Abs(deltaY) > 2)
                {
                    //Console.WriteLine($"Drag start! {x} {y} {widget.HeldNow}");
                    dragging = true;
                    OnDragStart?.Invoke(x, y);
                }
                else
                {
                    return;
                }
            }
            
            //Console.WriteLine($"Drag {x} {y}");
            switch (Mode)
            {
                case DragMode.Global:
                    OnDrag?.Invoke(x, y);
                    break;
                case DragMode.Delta:
                    OnDrag?.Invoke(deltaX, deltaY);
                    break;
            }
        }
    }
}
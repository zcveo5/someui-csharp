using System.Numerics;
using someui.Widget.Widgets;

namespace someui.Widgets;

public class HeaderWidget : SceneWidget
{
    public HeaderWidget(Window window) : base(window.HeaderWidget, window)
    {
        ChildDirection = Direction.Row;
        var buttonsPlaceholder = new SceneWidget(this)
        {
            CurrentSizeHint = () =>
                new Vector2(window.Backend.SystemButtonsSize.Right, window.Backend.SystemButtonsSize.Bottom)
        };
        buttonsPlaceholder.Place(PlacementConfig.Auto);
        
        Console.WriteLine($"HeaderWidget {window.Backend.SystemButtonsSize} {window.Backend.NeedSystemButtonsCreate}");
        
        if (window.Backend.NeedSystemButtonsCreate)
        {
            var buttons = new SceneWidget(this);
            buttons.ChildDirection = Direction.Row;
            buttons.Place(PlacementConfig.Auto);
            buttons.PlacementConfig.HoriAnchor = HoriAnchor.Right;
            buttons.CreateButton("close", window.Close);
        }
    }
}
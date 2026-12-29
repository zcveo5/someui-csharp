using someui.Widgets.ContentWidgets;

namespace someui.Widgets;

public static class EasyCreationExtension
{
    public static SimpleLabel CreateSimpleLabel(this SceneWidget widget, string text, PlacementConfig? placementConfig = null)
    {
        var wdg = SimpleLabel.MakeString(widget, text);
        wdg.Place(placementConfig ?? PlacementConfig.Auto);
        return wdg;
    }
    
    //public static Button CreateButton(this SceneWidget widget, string text, Action? command = null, PlacementConfig? placementConfig = null)
    //{
    //    var wdg = new Button(widget, text, command);
    //    wdg.Place(placementConfig ?? PlacementConfig.Auto);
    //    return wdg;
    //}
    
    public static SceneWidget CreateContainer(this SceneWidget widget, PlacementConfig? placementConfig = null)
    {
        var wdg = new SceneWidget(widget);
        wdg.Place(placementConfig ?? PlacementConfig.Auto);
        return wdg;
    }
}
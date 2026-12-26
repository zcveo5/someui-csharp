namespace someui;

public struct WindowOptions
{
    public string Title = "someui";
    public int Width = 600;
    public int Height = 400;
    public SceneWidget? RootWidget = null;
    public bool ContextMenu = false;

    public WindowOptions()
    { }
}
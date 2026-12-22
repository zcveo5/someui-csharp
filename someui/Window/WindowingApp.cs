using someui.Drawing;

namespace someui;


public interface IWindowingApp
{
    ISharedContext GetSharedContext();
    
    void Run(Action ready);
    WindowBackend Create(WindowOptions windowOptions);
    void Post(Action action);
    void CallAt(TimeSpan dateTime, Action action);
    void Quit();
}
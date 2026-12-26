using someui.Drawing;

namespace someui;


public interface IWindowingApp
{
    bool IsMobile { get; }
    
    ISharedContext GetSharedContext();
 
    void Run(Action ready);
    WindowBackend Create(WindowOptions windowOptions);
    void Post(Action action);
    void CallAfter(Action action, TimeSpan dateTime);
    void CallSoon(Action action);
    void Quit();

    void Log(string log);
}
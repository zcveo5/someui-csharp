namespace someui.Drawing;

public interface ISharedContext : IDisposable
{
    IWindowContext CreateContext(WindowBackend backend);
}
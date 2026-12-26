using someui.Drawing;

namespace someui.Backend.GLFW;

public class RasterSharedContext: ISharedContext
{
    public IWindowContext CreateContext(WindowBackend backend)
    {
        return new RasterWindowContext(backend);
    }

    public void Dispose() {}
}
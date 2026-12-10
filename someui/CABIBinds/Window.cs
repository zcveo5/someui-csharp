using someui.Interop;

namespace someui.CABIBinds;

public static class WindowExport
{
    private static ThreadLocal<string?> _lastErrorStorage = new();

    private static string? LastError
    {
        get
        {
            if (!_lastErrorStorage.IsValueCreated)
                _lastErrorStorage.Value = "";
            return _lastErrorStorage.Value;
        }
        set
        {
            if (!_lastErrorStorage.IsValueCreated)
                _lastErrorStorage.Value = "";
            _lastErrorStorage.Value = value;
        }
    }
    
    [PyExport]
    public static IntPtr GetLastError()
    {
        if (string.IsNullOrEmpty(LastError)) return 0;
        var curError = new string(LastError);
        LastError = "";
        return NativeHandles.GetStringPtr(curError);
    }
    
    [PyExport]
    public static IntPtr Create(IntPtr rootWidgetPtr, IntPtr titleStrPtr, int width = 600, int height = 400)
    {
        var title = NativeHandles.ReadString(titleStrPtr);
        var validWidget = NativeHandles.TryGet<SceneWidget>(rootWidgetPtr, out var widget);
        if (!validWidget || widget == null)
        {
            LastError += $"someui_window_create error: Error creating window: isWidgetValid: {validWidget}, Widget: {widget?.ToString() ?? "Null"}";
            return 0;
        }
        var window = new Window(widget, title, width, height);
        return NativeHandles.AllocHandle(window);
    }

    [PyExport]
    public static void AddDebugBehavior(IntPtr window)
    {
        if (NativeHandles.TryGet<Window>(window, out var value) && value != null)
            value.AddBehavior(new WindowDebugBehavior());
    }
    
    [PyExport]
    public static void Run(IntPtr window)
    {
        if (NativeHandles.TryGet<Window>(window, out var value) && value != null)
            value.Run();
    }
}
using SkiaSharp;
using someui.Interop;

namespace someui.CABIBinds;

public static class LabelExport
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
    public static IntPtr Create(IntPtr parentWdgPtr, IntPtr strTextPtr, uint bgColor, uint fgColor)
    {
        SceneWidget? parent = null;
        if (NativeHandles.TryGet<SceneWidget>(parentWdgPtr, out var value))
            parent = value;
        if (parent == null)
        {
            LastError = "Label.Create: parentWdgPtr invalid";
            return 0;
        }
        var text = NativeHandles.ReadString(strTextPtr);
        var wdg = new Label(parent, text, backgroundColor: new SKColor(bgColor), textColor: new SKColor(fgColor));
        return NativeHandles.AllocHandle(wdg);
    }
}
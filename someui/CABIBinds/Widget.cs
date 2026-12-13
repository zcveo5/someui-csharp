using someui.Interop;

namespace someui.CABIBinds;

using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
public struct ExportPlacementValue
{
    public PlacementType Type;
    public float Value;
    
    public readonly PlacementValue ToValue() => new(Type, Value);

    public static ExportPlacementValue FromValue(in PlacementValue v) => new()
    {
        Type = v.Type,
        Value = v.Value
    };    
}

[StructLayout(LayoutKind.Sequential)]
public struct ExportPlacementConfig
{
    public ExportPlacementValue X;
    public ExportPlacementValue Y;
    public ExportPlacementValue Width;
    public ExportPlacementValue Height;
    
    public readonly PlacementConfig ToConfig() => new(
        X.ToValue(),
        Y.ToValue(),
        Width.ToValue(),
        Height.ToValue()
    );

    public static ExportPlacementConfig FromConfig(in PlacementConfig c) => new()
    {
        X = ExportPlacementValue.FromValue(c.X),
        Y = ExportPlacementValue.FromValue(c.Y),
        Width = ExportPlacementValue.FromValue(c.Width),
        Height = ExportPlacementValue.FromValue(c.Height)
    };
}

public static class SceneWidgetExport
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
    public static IntPtr Create(IntPtr parentWdgPtr)
    {
        SceneWidget? parent = null;
        if (NativeHandles.TryGet<SceneWidget>(parentWdgPtr, out var value))
            parent = value;
        var wdg = new SceneWidget(parent);
        return NativeHandles.AllocHandle(wdg);
    }
    
    [PyExport]
    public static void Destroy(IntPtr widget)
    {
        if (!NativeHandles.TryGet<SceneWidget>(widget, out var value))
            return;
        value?.Dispose();
    }
    
    [PyExport]
    public static void Place(IntPtr widget, ExportPlacementConfig config)
    {
        if (!NativeHandles.TryGet<SceneWidget>(widget, out var value))
            return;
        value?.Place(config.ToConfig());
    }
}
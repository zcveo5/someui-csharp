using System;
using System.Numerics;
using someui.Widget;

namespace someui.CrossPlatformHeaderless;

public abstract class NativeHeaderless : IDisposable
{
    public abstract void Enable();
    public abstract void Disable();
    
    public virtual void StartWindowDrag() {}
    public virtual void HandleHeaderDoubleClick() {}
    
    public abstract Vector2 GetSystemButtonsSize();
    public void Dispose() { }
}
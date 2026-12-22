namespace someui;

public abstract class WindowBehavior
{
    public virtual void OnAttach(SilkWindow window) {}
    public virtual void BeforeSceneRebuild(SilkWindow window){}
    public virtual void OnSceneRebuild(SilkWindow window){}
    public virtual void BeforeFlatChange(SilkWindow window){}
    public virtual void OnFlatChange(SilkWindow window) {}
}
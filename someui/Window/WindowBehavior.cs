namespace someui;

public abstract class WindowBehavior
{
    public virtual void OnAttach(Window window) {}
    public virtual void BeforeSceneRebuild(Window window){}
    public virtual void OnSceneRebuild(Window window){}
    public virtual void BeforeFlatChange(Window window){}
    public virtual void OnFlatChange(Window window) {}
}
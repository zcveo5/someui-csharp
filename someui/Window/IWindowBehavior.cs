namespace someui;

public interface IWindowBehavior
{
    public void OnAttach(Window window);
    public void BeforeSceneRebuild(Window window);
    public void OnSceneRebuild(Window window);
    public void BeforeFlatChange(Window window);
    public void OnFlatChange(Window window);
}
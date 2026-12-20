using someui.Widget;

namespace someui;

public abstract class WidgetBehavior
{
    public virtual void OnAttach(BaseWidget widget) {}
    public virtual void OnDeattach(BaseWidget widget) {}
    public virtual void OnActualCordsSet(BaseWidget widget, float x, float y, float width, float height) {}
    public virtual bool? HittestOverride(float x, float y) => null;
}
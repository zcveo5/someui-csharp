using someui;
using someui.Backend.iOS;
using someui.Widget.Widgets;

var app = new IosWindowingApp();

app.Run(() =>
{
    var window = new Window(app, new WindowOptions());
    window.Body.CreateLabel($"Hello World! {window.Backend.SafeInsets}\n{window.Body.ContentInset}");
    window.Body.CreateLabel($"{window.Backend.WindowContext}");
    window.Body.CreateButton("Test");
});
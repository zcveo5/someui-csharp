using SkiaSharp;
using someui;
using someui.Backend.Macos;
using someui.Widget;

var app = new MacWindowingApp();

app.Run(() =>
{
    var window = app.Create(new WindowOptions());

    window.WindowContext.Resize((int)window.Size.X, (int)window.Size.Y, window.ScaleFactor);

    window.OnRedraw += surface =>
    {
        surface.Canvas.Clear(SKColors.CornflowerBlue);
    };
});
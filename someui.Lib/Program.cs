using SkiaSharp;
using someui;
using someui.Backend.GLFW;
using someui.Widget.Widgets;

var app = new GlfwWindowingApp();
app.Run(() =>
{
    var window = new Window(app, new WindowOptions());
    var swt = new Switch(window.Body, (v) =>
    {
        window.Body.ContentInset = v ? Thickness.All(10) : Thickness.Zero;
    });
    swt.Place(PlacementConfig.Auto);

    var r = window.Body;
    r.CreateButton("Test 123");
    r.CreateLabel("Label..");
    r.CreateLabel("SVG Test:");
    List<string> svgs =
    [
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" class=\"lucide lucide-x preview-icon\"><path d=\"M18 6 6 18\"/><path d=\"m6 6 12 12\"/></svg>",
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" class=\"lucide lucide-check preview-icon\"><path d=\"M20 6 9 17l-5-5\"/></svg>",
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" class=\"lucide lucide-brain preview-icon\"><path d=\"M12 18V5\"/><path d=\"M15 13a4.17 4.17 0 0 1-3-4 4.17 4.17 0 0 1-3 4\"/><path d=\"M17.707 6.294A3 3 0 1 0 12 5a3 3 0 1 0-5.707 1.294\"/><path d=\"M17.996 5.125a4 4 0 0 1 2.526 5.77\"/><path d=\"M18 18a4 4 0 0 0 2-7.465\"/><path d=\"M19.967 17.482a4 4 0 1 1-7.967.517 4 4 0 1 1-7.967-.517\"/><path d=\"M6 18a4 4 0 0 1-2-7.465\"/><path d=\"M6.004 5.125a4 4 0 0 0-2.526 5.77\"/></svg>",
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" class=\"lucide lucide-house preview-icon\"><path d=\"M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8\"/><path d=\"M3 10a2 2 0 0 1 .709-1.528l7-6a2 2 0 0 1 2.582 0l7 6A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z\"/></svg>"
    ];

    foreach (var svg in svgs)
    {
        var svgWidget = new someui.Widgets.Svg(r, svg: svg) {Tint = SKColors.White};
        svgWidget.CurrentSizeHint = svgWidget.SvgSizeHint;
        svgWidget.Place(PlacementConfig.Auto);
    }
});
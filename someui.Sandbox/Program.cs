using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Silk.NET.Input;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.Animators;
using someui.DrawSurface;
using someui;
using someui.Widget;
using someui.Widget.Widgets;
using Button = someui.Widget.Widgets.Button;

namespace someui.Sandbox;

#if true
public class BlurCnt(SceneWidget parent, SKColor color, float sigma) : Container(parent, color)
{
    private readonly int _padding = (int)(sigma * 3);
    private readonly SKPaint _blurPaint = new()
    {
        ImageFilter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp)
    };

    public override void Dispose()
    {
        base.Dispose();
        _blurPaint.ImageFilter.Dispose();
        _blurPaint.Dispose();
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var drawRect = DrawRect();
        ctx.Save();

        var sx = RealWindow?.ScalingX ?? 1f;
        var sy = RealWindow?.ScalingY ?? 1f;

        var iRect = SKRectI.Create(
            (int)((drawRect.Left - _padding) * sx),
            (int)((drawRect.Top - _padding) * sy),
            (int)((drawRect.Width + _padding * 2) * sx),
            (int)((drawRect.Height + _padding * 2) * sy)
        );

        using var subsetImage = surface.Snapshot(iRect);

        if (subsetImage != null)
        {
            var dstRect = new SKRect(-_padding, -_padding, ActualWidth + _padding, ActualHeight + _padding);
            ctx.DrawImage(subsetImage, dstRect, new SKSamplingOptions(SKFilterMode.Linear), _blurPaint);
        }

        ctx.Restore();
        
        base.DrawContent(ctx, surface);
    }
}


class WidgetAnimCordsExtension(bool allowClipChange = true) : WidgetBehavior
{
    private Animator4D? _cordAnim;

    private RectangleF _renderRect = new (0f, 0f, 0f, 0f);

    public override void OnAttach(BaseWidget widget)
    {
        widget.ClipSelf = false;
        _renderRect = new (widget.ActualGlobalX, widget.ActualGlobalY, widget.ActualWidth, widget.ActualHeight);
        _cordAnim = new Animator4D(widget.RealWindow!, (v) =>
        {
            _renderRect = v;
            if (allowClipChange)
                widget.ClipSelf = !_cordAnim?.IsRunning ?? true;
        } );
        widget.DrawRectOverride = DrawRectGetter;
    }

    public SKRect DrawRectGetter() => new (_renderRect.Left, _renderRect.Top, _renderRect.Right, _renderRect.Bottom);

    public override void OnActualCordsSet(BaseWidget widget, float x, float y, float width, float height)
    {
        if (_cordAnim != null)
            _cordAnim.Start(_renderRect,
                new RectangleF(x, y, width, height));
        else
            _renderRect = new RectangleF(x, y, width, height);
    }
}

class Img : SceneWidget
{
    private const float MaxYawRad = 0.24f;
    private const float MaxPitchRad = 0.20f;
    private const float Perspective = 0.0014f;

    private SKImage? _image;
    private SKImage? _imageFull;
    private SKImage? _imageSmall;
    private float _scale = 1f;
    private float _yaw;
    private float _pitch;

    private readonly Animator1D _scaleAnimator;
    private readonly Animator1D _yawAnimator;
    private readonly Animator1D _pitchAnimator;

    private bool _isExpanded;
    private readonly BaseWidget? _oldParent;

    private readonly int _maxSize;

    private float ScaleWithAnim
    {
        set
        {
            float start = _scaleAnimator.IsRunning ? _scaleAnimator.Current : _scale;
            _scaleAnimator.Start(start, value);
            _scale = value;
        }
    }

    public Img(SceneWidget parent, string path, int maxSize = 1048) : base(parent)
    {
        _maxSize = maxSize;
        AddBehavior(new WidgetAnimCordsExtension(false));
        
        _oldParent = Parent;
        ClipSelf = false;
        var win = RealWindow ?? parent.RealWindow!;

        _scaleAnimator = new Animator1D(win, v =>
        {
            _scale = v;
            if (_scale > 1)
            {
                ZIndex = Parent!.PeakZ() + 1;
                ClipSelf = false;
            }
            else
            {
                ZIndex = Parent!.ZIndex + 1;
                ClipSelf = false;
            }
        }, smoothTime: 0.10f, epsilon: 0.01f);
        _yawAnimator = new Animator1D(win, v => _yaw = v, smoothTime: 0.10f, epsilon: 0.01f);
        _pitchAnimator = new Animator1D(win, v => _pitch = v, smoothTime: 0.10f, epsilon: 0.01f);
        
        SetImage(path);

        MouseEvents.OnHoverEnter += (_, _) =>
        {
            ZIndex = Parent!.PeakZ() + 1;
            SetTarget();
        };
        MouseEvents.OnHover += UpdateLookAtCursor;
        MouseEvents.OnHoverExit += (_, _) =>
        {
            SetTarget();
            _yawAnimator.Start(_yaw, 0f);
            _pitchAnimator.Start(_pitch, 0f);
        };
        MouseEvents.OnLeftButtonPress += (_, _) => SetTarget();

        OnDispose += () =>
        {
            _imageFull?.Dispose();
            _imageSmall?.Dispose();
        };

        if (_image == null) return;
        
        RequiredWidth = _image.Width;
        RequiredHeight = _image.Height;
    }

    public void SetImage(string path)
    {
        _imageFull?.Dispose();
        _imageSmall?.Dispose();
        _imageFull = LoadThumbnail(path, _maxSize);
        _imageSmall = LoadThumbnail(path, 200);
        _image = _imageSmall;
    }
    
    private static SKImage LoadThumbnail(string path, int maxSide = 1048)
    {
        using var codec = SKCodec.Create(path);
        var info = codec.Info;

        // Если картинка уже меньше 500x500 — не апскейлим, отдаём как есть
        if (info.Width <= maxSide && info.Height <= maxSide)
        {
            using var origBmp = SKBitmap.Decode(codec);
            return SKImage.FromBitmap(origBmp);
        }

        // Считаем пропорциональный размер так, чтобы большая сторона была <= maxSide
        float scale = MathF.Min((float)maxSide / info.Width, (float)maxSide / info.Height);
        int targetW = Math.Max(1, (int)MathF.Round(info.Width * scale));
        int targetH = Math.Max(1, (int)MathF.Round(info.Height * scale));

        // Просим кодек подобрать ближайший поддерживаемый размер декодирования
        var scaledDims = codec.GetScaledDimensions(scale);
        using var decodedBmp = new SKBitmap(scaledDims.Width, scaledDims.Height, info.ColorType, info.AlphaType);
        codec.GetPixels(decodedBmp.Info, decodedBmp.GetPixels());

        if (decodedBmp.Width == targetW && decodedBmp.Height == targetH)
            return SKImage.FromBitmap(decodedBmp);

        // Доводим до точных targetW x targetH (актуально для PNG, где кодек не режет размер при чтении)
        using var resizedBmp = decodedBmp.Resize(
            new SKImageInfo(targetW, targetH, info.ColorType, info.AlphaType),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
        );

        return SKImage.FromBitmap(resizedBmp);
    }
    
    private void UpdateLookAtCursor(float x, float y)
    {
        if (ActualWidth <= 0f || ActualHeight <= 0f)
            return;

        float centerX = ActualGlobalX + ActualWidth * 0.5f;
        float centerY = ActualGlobalY + ActualHeight * 0.5f;

        float halfW = MathF.Max(1f, ActualWidth * 0.5f);
        float halfH = MathF.Max(1f, ActualHeight * 0.5f);

        // Нормализованное положение курсора относительно центра виджета: [-1 .. 1]
        float nx = Math.Clamp((x - centerX) / halfW, -1f, 1f);
        float ny = Math.Clamp(-(y - centerY) / halfH, -1f, 1f);

        // Знаки подбираются под направление «взгляда» к курсору
        float targetYaw = nx * MaxYawRad;
        float targetPitch = -ny * MaxPitchRad;

        _yawAnimator.Start(_yaw, targetYaw);
        _pitchAnimator.Start(_pitch, targetPitch);
    }

    private void SetTarget()
    {
        var target = 1f;
        if (HeldNow)
            target = 0.9f;
        else if (HoveredNow)
            target = 1.3f;
        if (_isExpanded)
            target *= 0.5f;
        
        ScaleWithAnim = target;
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        base.DrawContent(ctx, surface);
        var drawRect = DrawRect();
        
        if (_image == null)
            return;

        float cx = drawRect.Width * 0.5f;
        float cy = drawRect.Height * 0.5f;

        float cosYaw = MathF.Cos(_yaw);
        float sinYaw = MathF.Sin(_yaw);
        float cosPitch = MathF.Cos(_pitch);
        float sinPitch = MathF.Sin(_pitch);

        // Комбинируем горизонтальный поворот (yaw) и вертикальный наклон (pitch) с перспективой
        var tiltMatrix = new SKMatrix(
            scaleX: cosYaw * _scale,
            skewX: sinYaw * sinPitch * Perspective * 250f,
            transX: 0f,
            skewY: 0f,
            scaleY: cosPitch * _scale,
            transY: 0f,
            persp0: sinYaw * Perspective,
            persp1: sinPitch * Perspective,
            persp2: 1f
        );

        ctx.Save();
        ctx.Translate(cx, cy);
        ctx.Concat(in tiltMatrix);
        ctx.Translate(-cx, -cy);

        ctx.DrawImage(_image, new SKRect(0, 0, drawRect.Width, drawRect.Height), SKSamplingOptions.Default);
        ctx.Restore();
    }

    public override string? GetDebugString()
    {
        return base.GetDebugString() ?? "" + $"\nIsFull: {_image == _imageFull}\nFullSize: {_imageFull?.Width}x{_imageFull?.Height}\nSmallSize: {_imageSmall?.Width}x{_imageSmall?.Height}";
    }
}


class GridContainer(BaseWidget parent, SKColor bg, int elementsInRow) : Container(parent, bg)
{
    public int ElementsInRow = Math.Max(1, elementsInRow);

    private int _curCol;
    private int _curRow;
    private float _curY;
    private readonly List<float> _rowHeights = new();

    public override void Measure()
    {
        _rowHeights.Clear();

        float gap = ChildrenPlacementConfig.Gap;
        float maxRowWidth = 0;
        float currentRowWidth = 0;
        float currentRowHeight = 0;
        int col = 0;

        foreach (var child in SceneChildren)
        {
            if (ChildrenPlacementConfig.Propagate)
                child.Measure();

            if (col > 0) currentRowWidth += gap;
            currentRowWidth += child.ActualWidth;
            currentRowHeight = Math.Max(currentRowHeight, child.ActualHeight);
            col++;

            if (col >= ElementsInRow)
            {
                _rowHeights.Add(currentRowHeight);
                maxRowWidth = Math.Max(maxRowWidth, currentRowWidth);
                currentRowWidth = 0;
                currentRowHeight = 0;
                col = 0;
            }
        }

        // Хвост (если последняя строка заполнена не до конца)
        if (col > 0)
        {
            _rowHeights.Add(currentRowHeight);
            maxRowWidth = Math.Max(maxRowWidth, currentRowWidth);
        }

        if (!ChildrenPlacementConfig.Propagate) return;

        float totalHeight = _rowHeights.Sum() + gap * Math.Max(0, _rowHeights.Count - 1);

        RequiredWidth = maxRowWidth + ChildrenPlacementConfig.Margins.Left + ChildrenPlacementConfig.Margins.Right;
        RequiredHeight = totalHeight + ChildrenPlacementConfig.Margins.Top + ChildrenPlacementConfig.Margins.Bottom;
    }

    public override (float?, float?, float, float, float) ResolvePlace(SceneWidget child, float auto)
    {
        var margins = ChildrenPlacementConfig.Margins;
        float gap = ChildrenPlacementConfig.Gap;

        // Внутренняя область контейнера за вычетом отступов
        float innerWidth = ActualWidth - margins.Left - margins.Right;
        float cellWidth = (innerWidth - gap * (ElementsInRow - 1)) / ElementsInRow;
        float cellHeight = _rowHeights[_curRow];

        float x = margins.Left + _curCol * (cellWidth + gap);
        float y = margins.Top + _curY;

        // Сдвигаем курсор для следующего вызова ResolvePlace
        _curCol++;
        if (_curCol >= ElementsInRow)
        {
            _curCol = 0;
            _curY += cellHeight + gap;
            _curRow++;
        }
        
        // 5-й параметр (auto / z-index / baseline — подставь то, что ожидает твой базовый Container)
        return (x, y, cellWidth, cellHeight, auto);
    }

    public override void RebuildScene(int level = 0, bool forceDirtyFromParent = false)
    {
        Measure();
        _curCol = 0;
        _curRow = 0;
        _curY = 0;
        base.RebuildScene(level, forceDirtyFromParent);
    }
}

class MenuContainer : Container
{
    private SilkWindow _rootWindow;
    private SKPaint _counterPaint;
    
    public MenuContainer(BaseWidget parent, SKColor bg, SKColor counterColor, SilkWindow rootWindow) : base(parent, bg)
    {
        _rootWindow = rootWindow;
        _counterPaint = new SKPaint
        {
            Color = counterColor,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f
        };

        OnDispose += _counterPaint.Dispose;
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        base.DrawContent(ctx, surface);
        if (_rootWindow.GetWindow().WindowState != WindowState.Maximized) return;
        ctx.DrawRect(DrawRect(), _counterPaint);
    }
}


class Slider : SceneWidget
{
    private float _from;
    private float _to;
    private float _value;

    public float From
    {
        get => _from;
        set { _from = value; Value = _value; }
    }

    public float To
    {
        get => _to;
        set { _to = value; Value = _value; }
    }

    public float Value
    {
        get => _value;
        set
        {
            float clamped = Math.Clamp(value, Math.Min(_from, _to), Math.Max(_from, _to));
            if (Math.Abs(_value - clamped) < float.Epsilon) return;

            _value = clamped;
            ValueChange?.Invoke(_value);
            RealWindow?.Invalidate();
        }
    }

    public event Action<float>? ValueChange;

    private readonly SKPaint _trackBgPaint;
    private readonly SKPaint _trackFillPaint;
    private readonly SKPaint _thumbPaint;

    public Slider(SceneWidget parent, float from, float to, Action<float>? valueCallback = null, SKColor? bg = null, SKColor? fg = null) : base(parent)
    {
        var accent = fg ?? SKColors.White;
        _trackBgPaint = new SKPaint { Color = bg ?? new SKColor(80, 80, 80), IsAntialias = true };
        _trackFillPaint = new SKPaint { Color = accent.WithAlpha(180), IsAntialias = true };
        _thumbPaint = new SKPaint { Color = accent, IsAntialias = true };

        _from = from;
        _to = to;
        _value = from;
        if (valueCallback != null) ValueChange += valueCallback;

        MouseEvents.OnLeftButtonPress += (x, y) => UpdateFromMouse(x);
        MouseEvents.OnHover += (x, y) =>
        {
            if (HeldNow) UpdateFromMouse(x);
        };

        RequiredWidth = 100;
        RequiredHeight = 28;
        
        OnDispose += () =>
        {
            _thumbPaint.Dispose();
            _trackBgPaint.Dispose();
            _trackFillPaint.Dispose();
        };
    }

    private void UpdateFromMouse(float globalMouseX)
    {
        var rect = DrawRect();
        float thumbRadius = (rect.Height - 6f) / 2f;
        float usableWidth = Math.Max(1f, rect.Width - thumbRadius * 2f);
        float localX = globalMouseX - ActualGlobalX - thumbRadius;

        float t = Math.Clamp(localX / usableWidth, 0f, 1f);
        Value = _from + t * (_to - _from);
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var rect = DrawRect();
        float centerY = rect.Height / 2f;
        float trackHeight = 6f;
        float thumbRadius = (rect.Height - 6f) / 2f;

        float range = _to - _from;
        float t = Math.Abs(range) > float.Epsilon ? Math.Clamp((_value - _from) / range, 0f, 1f) : 0f;
        float thumbX = thumbRadius + t * Math.Max(0f, rect.Width - thumbRadius * 2f);

        // Фон трека
        ctx.DrawRoundRect(thumbRadius, centerY - trackHeight / 2f, rect.Width - thumbRadius * 2f, trackHeight, trackHeight / 2f, trackHeight / 2f, _trackBgPaint);

        // Заполненная часть трека
        ctx.DrawRoundRect(thumbRadius, centerY - trackHeight / 2f, Math.Max(0f, thumbX - thumbRadius), trackHeight, trackHeight / 2f, trackHeight / 2f, _trackFillPaint);

        // Круглый бегунок
        ctx.DrawCircle(thumbX, centerY, thumbRadius, _thumbPaint);
    }

    public override void Dispose()
    {
        base.Dispose();
        _trackBgPaint.Dispose();
        _trackFillPaint.Dispose();
        _thumbPaint.Dispose();
    }
}
public class Notifications(SceneWidget parent) : SceneWidget(parent), IDebuggable
{
    public void NotifyText(string text)
    {
        var lbl = new Label(this, text);
        NotifyWidget(lbl);
    }

    public void NotifyWidget(SceneWidget widget, bool destroy = true, float timeout = 5f)
    {
        if (widget.Parent != this)
            widget.SetParent(this);
        widget.Place(PlacementConfig.Auto);
        if (timeout < 0) return;
        someui.SilkWindow.CallAfter(() => DestroyWrapper(widget, destroy), timeout);
    }

    public void DestroyWrapper(SceneWidget widget, bool destroy)
    {
        if (widget.Hittest(widget.RealWindow?.CursorX ?? 0, widget.RealWindow?.CursorY ?? 0))
        {
            someui.SilkWindow.CallAfter(() => DestroyWrapper(widget, destroy), 1f);
            return;
        }

        switch (destroy)
        {
            case true when widget.Alive:
                widget.Dispose();
                return;
            case false:
                widget.Enabled = false;
                break;
        }
    }

    public void CreateUi(SceneWidget parent)
    {
        parent.CreateButton("Create Test hello", () => NotifyText("Hello world!"));
    }
}

class Progressbar : SceneWidget
{
    private SKPaint _bg = new SKPaint() {Color = SKColors.Gray};
    private SKPaint _fg = new SKPaint() {Color = SKColors.White};

    public Progressbar(SceneWidget parent) : base(parent)
    {
        RequiredWidth = 100;
        RequiredHeight = 10;
        OnDispose += () =>
        {
            _bg.Dispose();
            _fg.Dispose();
        };
    }

    public float Value
    {
        get;
        set
        {
            field = value;
            RealWindow?.Invalidate();
        }
    } = 0f;

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var r = DrawRect();
        ctx.DrawRoundRect(r, 5f, 5f, _bg);
        var valueWidth = r.Width * Value;
        ctx.DrawRoundRect(new SKRect(0, 0, valueWidth, ActualHeight), 5f, 5f, _fg);
    }
}

public static class Program
{
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static readonly string ImagesDir = Path.Join(Home, ".someui-tests/Images");
    
    static void AssignMenu(BaseWidget menuOwner, SceneWidget menuContent, SilkWindow rootWindow, SilkWindow menuWindow)
    {
        menuContent.Tags.Add("$MenuContentWidget");
        menuContent.PlacementConfig.X.Type = PlacementType.FromRequired;
        menuContent.PlacementConfig.Y.Type = PlacementType.FromRequired;
        menuContent.Enabled = false;
        rootWindow.FocusWidget += (wdg) =>
        {
            if (wdg != menuContent && menuContent.Enabled)
                menuContent.Enabled = false;
        };
        menuOwner.MouseEvents.OnRightButtonRelease += (x, y) =>
        {
            //Console.WriteLine($"Window state: {rootWindow.GetWindow().WindowState}");
            if (rootWindow.GetWindow().WindowState != WindowState.Maximized)
            {
                foreach (var child in menuWindow.RootWidget.Children)
                {
                    child.Enabled = false;
                }
                menuContent.Enabled = true;
                if (menuContent.Parent != menuWindow.RootWidget)
                    menuContent.SetParent(menuWindow.RootWidget);
                menuContent.SetPosition(0, 0);
                menuWindow.Show();
                menuWindow.InvalidateScene();
                menuWindow.SetPosition((int)(rootWindow.X + x), (int)(rootWindow.Y + y));
                //Console.WriteLine($"Open MENU for {menuContent}");
            }
            else
            {
                foreach (var child in rootWindow.RootWidget.Children.Where(child => child.Tags.Contains("$MenuContentWidget")))
                    child.Enabled = false;
                menuWindow.Hide();
                if (menuContent.Parent != rootWindow.RootWidget)
                    menuContent.SetParent(rootWindow.RootWidget);
                menuContent.ZIndex = rootWindow.RootWidget.PeakZ() + 1;
                menuContent.SetPosition(x, y);
                menuContent.Enabled = true;
                rootWindow.InvalidateScene();
            }
        };
    }

    private static WindowCreateResult menuWindow;
    private static WindowCreateResult rootWindow;
    
    static void ReloadImages(SceneWidget cnt, int maxSize = 1048)
    {
        foreach (var child in new List<BaseWidget>(cnt.Children))
        {
            if (child.Tags.Contains("LoadedImage"))
                child.Dispose();
        }
        foreach (var imgPath in Directory.EnumerateFiles(ImagesDir))
        {
            var ext = imgPath.Split('.').Last().ToLowerInvariant();
            if (ext != "png" && ext != "jpeg" && ext != "jpg") continue;
            var lbl1 = new Img(cnt, imgPath, maxSize);
            lbl1.Tags.Add("LoadedImage");
            lbl1.SetActualSizes(0, 0,200, 200);
            lbl1.Menu.Add(() => [new ContextMenuItem(imgPath), 
                new ContextMenuItem("Delete", () =>
            {
                File.Delete(imgPath);
                ReloadImages(cnt, maxSize);
            }),
                new ContextMenuItem("Duplicate", () =>
                {
                    File.Copy(imgPath, $"{imgPath}{Random.Shared.GetHexString(12)}.{ext}");
                    ReloadImages(cnt, maxSize);
                })
            ]);
        }
        cnt.InvalidateScene();
    }

    private static Label _ovAddFileLbl;
    private static Container _fDropOverlay;
    private static string[]? _currentFileDropOverlay;
    private static SceneWidget? _cnt;

    static void OverlayAddFile(string[] files)
    {
        _fDropOverlay.Enabled = true;
        _currentFileDropOverlay = files;
        _ovAddFileLbl.Text = (string.Concat(files));
    }

    static void CommitAddFile(string[] paths)
    {
        foreach (var path in paths)
        {
            var ext = path.Split('.').Last().ToLowerInvariant();
            if (ext != "png" && ext != "jpeg" && ext != "jpg") continue;
            File.Copy(path, $"{ImagesDir}/{Random.Shared.GetHexString(16)}.{ext}");
        }
        ReloadImages(_cnt!);
    }

    static void Collect(BaseWidget root)
    {
        foreach (var child in root.Children)
        {
            Collect(child);
        }
    }
    
    public static void Main0()
    {
        //DebugLogger.EnabledHover = true;
        //DebugLogger.Initialize();
        
        Label.DefaultFontChain.Add("Dash");
        
        if (!Directory.Exists(ImagesDir))
            Directory.CreateDirectory(ImagesDir);

        var fontDir = Path.Join(Home, ".someui-assets/Fonts");
        
        if (!Directory.Exists(fontDir))
            Directory.CreateDirectory(fontDir);
        
        FontManager.FontLookup.Add(fontDir);
        
        var wnd1 = SilkWindow.MakeWithRootWidget(null,1000, 800);
        rootWindow = wnd1; 
        wnd1.Window.Propagate = false;
        wnd1.Window.GetWindow().FileDrop += OverlayAddFile;

        var debugBhv = new WindowDebugBehavior();
        rootWindow.Window.AddBehavior(debugBhv);

        var fontsDebug = debugBhv.GetPager().CreatePage("Fonts");

        fontsDebug.CreateLabel($"DefaultFontChain:\n{string.Join("\n", Label.DefaultFontChain)}\n(From bottom to up)");
        fontsDebug.CreateLabel($"DefaultFontSize: {Label.DefaultFontSize}");

        fontsDebug.CreateButton("Check availability", () =>
        {
            var ov = WindowDebugBehavior.Ask(rootWindow.Window);
            var pc = PlacementConfig.Auto;
            pc.HoriAnchor = HoriAnchor.Center;
            pc.VertAnchor = VertAnchor.Center;
            var root = new SceneWidget(ov, rootWindow.Window);
            root.Place(pc);
            var availText = "";
            var collection = new List<string>(Label.DefaultFontChain);
            collection.Reverse();
            var lastAvail = collection.Count - 1;
            for (int i = 0; i < collection.Count; i++)
            {
                var fontName = collection[i];
                var avail = FontManager.TypefaceCache.ContainsKey(fontName);
                if (avail && lastAvail > i)
                    lastAvail = i;
                if (!avail && lastAvail < i)
                    availText += $"{fontName}: Not tried\n";
                else if (!avail && lastAvail >= i)
                    availText += $"{fontName}: No\n";
                else
                    availText += $"{fontName}: Yes\n";
            }
            root.CreateLabel(availText);
            var buttons = root.CreateContainer();
            buttons.ChildrenPlacementConfig.ChildDirection = Direction.Row;
            buttons.CreateButton("Ok", ov.Dispose);
        });
        
        var wndControls = new BlurCnt(wnd1.Widget, SKColors.Gray.WithAlpha(127), 30)
        {
            Enabled = false
        };
        wndControls.Place(PlacementConfig.FullParent);
        var sldValLbl = new Label(wndControls, "Value: ", backgroundColor:SKColors.Transparent);
        sldValLbl.Place(PlacementConfig.Auto);
        var sldTest = new Slider(wndControls, 32, 4096, (v) =>
        {
            sldValLbl.Text = ($"Value: {v}");
        });
        sldTest.Place(PlacementConfig.Auto);
        sldTest.PlacementConfig.Width = PlacementValue.Fixed(400);

        var cnt = new GridContainer(wnd1.Widget, SKColors.Wheat, 5);
        _cnt = cnt;
        cnt.ChildrenPlacementConfig.Margins = new Margins { Left = 40, Top = 40, Right = 40, Bottom = 40 };
        cnt.ChildrenPlacementConfig.Propagate = true;
        cnt.Place(PlacementConfig.FullParent);
        cnt.ElementsInRow = (int)(cnt.ActualWidth / 100);

        cnt.OnActualSet += () =>
        {
            cnt.ElementsInRow = (int)(cnt.ActualWidth / 100);
        };
        
        var reloadImgsBtn = new Button(wndControls, "Reload images", () =>
        {
            ReloadImages(cnt, (int)sldTest.Value);
        }, backgroundIdleColor:SKColors.Gray);
        reloadImgsBtn.Place(PlacementConfig.Auto);
        
        ReloadImages(cnt);
        
        wnd1.Window.KeyboardChar += (kb, chr) =>
        {
            if (kb.IsKeyPressed(Key.Escape) && chr == 'Q')
            {
                wndControls.ZIndex = cnt.PeakZ() + 1;
                Console.WriteLine($"{wndControls.ZIndex} {cnt.PeakZ()}");
                wndControls.Enabled = !wndControls.Enabled;
            }
                
        };

        _fDropOverlay = new BlurCnt(wnd1.Widget, SKColors.Gray.WithAlpha(127), 30);
        _fDropOverlay.Enabled = false;
        _fDropOverlay.Place(PlacementConfig.FullParent);
        _ovAddFileLbl = new Label(_fDropOverlay, "");
        _ovAddFileLbl.Place(PlacementConfig.Auto);
        var fDropCommit = new Button(_fDropOverlay, "Commit", () =>
        {
            _fDropOverlay.Enabled = false;
            if (_currentFileDropOverlay == null) return;
            CommitAddFile(_currentFileDropOverlay);
        });
        fDropCommit.Place(PlacementConfig.Auto);

        var notifications = new Notifications(wnd1.Widget);
        notifications.Clickable = false;
        notifications.Hoverable = false;
        notifications.Place(new PlacementConfig(PlacementValue.Fixed(0), PlacementValue.Fixed(0), PlacementValue.Auto(), PlacementValue.Auto()));

        notifications.NotifyText("Shift+Esc+Q - Image controls");
        SilkWindow.CallAfter(() => cnt.RebuildScene(), 0.4f);

        FontManager.Find("Inter", out var interTf, false);
        FontManager.Find("JetBrainsMono", out var jbMonoTf, false);
        
        var interAvailable = interTf != null;
        var jbMonoAvailable = jbMonoTf != null;
        
        interTf?.Dispose();
        jbMonoTf?.Dispose();

        if (!interAvailable || !jbMonoAvailable)
        {
            var notifyCnt = new Container(notifications, counter: true);

            var lbl = new Label(notifyCnt, "Download: " + (!interAvailable ? "Inter " : "") + (!jbMonoAvailable ? "JetBrains Mono" : "") + " fonts?");
            lbl.Place(PlacementConfig.Auto);

            var buttons = new SceneWidget(notifyCnt);
            buttons.Place(PlacementConfig.Auto);
            buttons.ChildrenPlacementConfig.ChildDirection = Direction.Row;

            var ok = new Button(buttons, "Okay", () =>
            {
                notifyCnt.Dispose();
                if (!interAvailable)
                    DownloadWithProgress(notifications, "http://localhost:19872/inter", 
                        "Inter", Path.Join(fontDir, $"TempFontInter{Random.Shared.GetHexString(16)}.zip"), (path) => {
                            var zip = ZipFile.Open(path, ZipArchiveMode.Read);
                            ZipArchiveEntry? entry = null;
                            foreach (var exEntry in zip.Entries)
                            {
                                if (exEntry.Name != "Inter-VariableFont_opsz,wght.ttf") continue;
                                entry = exEntry;
                                break;
                            }

                            if (entry == null)
                            {
                                notifications.NotifyText("Not found Inter-VariableFont_opsz,wght.ttf");
                                File.Delete(path);
                                return;
                            }
                            var stream = entry.Open();
                            var destStream = File.Open(Path.Join(fontDir, "Inter.ttf"), FileMode.Create);
                            stream.CopyTo(destStream);
                            stream.Close();
                            stream.Dispose();
                            destStream.Flush();
                            destStream.Close();
                            destStream.Dispose();
                            Console.WriteLine("Wrote successfully");
                            File.Delete(path);
                        });
                if (!jbMonoAvailable)
                    DownloadWithProgress(notifications, "http://localhost:19872/mono", 
                        "JetBrains Mono", Path.Join(fontDir, $"TempFontJetbrains{Random.Shared.GetHexString(16)}.zip"),
                        (path) =>
                        {
                            var zip = ZipFile.Open(path, ZipArchiveMode.Read);
                            ZipArchiveEntry? entry = null;
                            foreach (var exEntry in zip.Entries)
                            {
                                if (exEntry.Name != "JetBrainsMono-Regular.ttf") continue;
                                entry = exEntry;
                                break;
                            }

                            if (entry == null)
                            {
                                notifications.NotifyText("Not found JetBrainsMono-Regular.ttf");
                                File.Delete(path);
                                return;
                            }
                            var stream = entry.Open();
                            var destStream = File.Open(Path.Join(fontDir, "JetBrainsMono.ttf"), FileMode.Create);
                            stream.CopyTo(destStream);
                            stream.Close();
                            destStream.Flush();
                            destStream.Close();
                            File.Delete(path);
                        });

            });
            var no = new Button(buttons, "No", notifyCnt.Dispose);
            
            ok.Place(PlacementConfig.Auto);
            no.Place(PlacementConfig.Auto);
            
            notifications.NotifyWidget(notifyCnt);
        }
        
        notifications.NotifyText("Hello");
        
        wnd1.Window.Run();
        //DebugLogger.Dispose();
    }
    
    private static readonly HttpClient _httpClient = new ();

    public static void DownloadWithProgress(Notifications notifications, string url, string title, string savePath, Action<string>? downloaded = null)
    {
        var downloadCnt = new Container(notifications, counter: true);
        var lbl = new Label(downloadCnt, $"{title} Starting...", backgroundColor:SKColors.Transparent);
        lbl.Place(PlacementConfig.Auto);
        var pb = new Progressbar(downloadCnt);
        pb.Place(new PlacementConfig(PlacementValue.Auto(), PlacementValue.Auto(), PlacementValue.Relative(1f), PlacementValue.Fixed(10)));
                
        notifications.NotifyWidget(downloadCnt, false, -1f);
        
        var progress = new Progress<DownloadProgress>(p =>
        {
            var upd = () =>
            {
                var pct = p.TotalBytes is > 0 ? p.BytesReceived * 100.0 / p.TotalBytes.Value : 0;
                if (p.TotalBytes > 0)
                {
                    lbl.Text = $"{title} {pct:F1}%";
                    pb.Value = (float)pct / 100;
                }
                else
                {
                    lbl.Text = $"{title}: {p.BytesReceived} / ???";
                }
                
            };

            SilkWindow.CallSoon(upd);
        });
        
        _ = Task.Run(async () =>
        {
            try
            {
                await DownloadFileAsync(_httpClient, url, savePath, progress);
                SilkWindow.CallSoon(() => lbl.Text = $"OK: saved at {savePath}");
                SilkWindow.CallAfter(() => notifications.DestroyWrapper(downloadCnt, false),5f);
                if (downloaded is not null)
                    SilkWindow.CallSoon(() => downloaded(savePath));
            }
            catch (Exception ex)
            {
                SilkWindow.CallSoon(() => lbl.Text = $"Error: {ex.Message}");
                SilkWindow.CallAfter(() => notifications.DestroyWrapper(downloadCnt, false),5f);
            }
        });
    }
    
    public sealed record DownloadProgress(long BytesReceived, long? TotalBytes);

    public static async Task DownloadFileAsync(
        HttpClient http,
        string url,
        string destinationPath,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken ct = default)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;

        await using var remoteStream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = new FileStream(
            destinationPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 4096,
            useAsync: true);

        byte[] buffer = new byte[4096];
        long totalRead = 0;

        while (true)
        {
            int read = await remoteStream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
            if (read == 0)
                break;

            await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
            totalRead += read;

            progress?.Report(new DownloadProgress(totalRead, totalBytes));
        }
    }
}
#endif
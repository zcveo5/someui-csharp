using System;
using Silk.NET.Input;
using SkiaSharp;

namespace someui;

public class Entry : Button
{
    private static Action<Entry>? FocusGot;

    public event Action<string>? OnEnter;
    public event Action<string>? OnValue;

    private readonly SKFont _font;
    private readonly SKPaint _caretPaint;

    private float[] _glyphOffsets = [0f];
    private int _caretIndex;
    private float _scrollX;
    private bool _isFocused;

    public float PaddingLeft { get; set; } = 6f;
    public float PaddingRight { get; set; } = 6f;
    public float CaretWidth { get; set; } = 2f;

    public Entry(
        SceneWidget parent,
        string initialValue,
        Action<string>? onEnter,
        Action<string>? onValue,
        string fontFamily = "Default",
        int fontSize = 14,
        SKTypeface? typeface = null,
        SKFont? font = null,
        SKColor? textColor = null,
        SKColor? backgroundIdleColor = null,
        SKColor? borderColor = null,
        SKColor? backgroundHoverColor = null,
        SKColor? backgroundHeldColor = null,
        bool flat = false,
        SKColor? caretColor = null)
        : base(
            parent,
            initialValue ?? string.Empty,
            null,
            fontFamily,
            fontSize,
            typeface,
            font,
            textColor,
            backgroundIdleColor,
            borderColor,
            backgroundHoverColor,
            backgroundHeldColor,
            flat)
    {
        _font = font ?? new SKFont(typeface ?? SKTypeface.Default, fontSize);
        _caretPaint = new SKPaint
        {
            Color = caretColor ?? textColor ?? SKColors.White,
            StrokeWidth = CaretWidth,
            IsStroke = true,
            IsAntialias = true
        };

        if (onEnter != null) OnEnter += onEnter;
        if (onValue != null) OnValue += onValue;

        FocusGot += OnGlobalFocusGot;
        Command += SetFocus;

        MouseEvents.OnLeftButtonPress += OnMouseDown;
        OnActualSet += () => EnsureCaretVisible();
        OnResize += () => EnsureCaretVisible();

        if (RealWindow != null)
        {
            RealWindow.KeyboardPress += OnKeyboardPress;
            RealWindow.KeyboardChar += OnKeyboardChar;
        }

        RebuildGlyphOffsets();
        _caretIndex = (Text ?? string.Empty).Length;
    }

    public void SetValue(string value)
    {
        var next = value ?? string.Empty;
        if (Text == next) return;

        Text = next;
        RebuildGlyphOffsets();
        _caretIndex = Math.Clamp(_caretIndex, 0, _glyphOffsets.Length - 1);
        EnsureCaretVisible();
        OnValue?.Invoke(Text);
        RealWindow?.Invalidate();
    }

    public int CaretIndex
    {
        get => _caretIndex;
        set
        {
            _caretIndex = Math.Clamp(value, 0, _glyphOffsets.Length - 1);
            EnsureCaretVisible();
            RealWindow?.Invalidate();
        }
    }

    private void OnGlobalFocusGot(Entry focused)
    {
        bool wasFocused = _isFocused;
        _isFocused = ReferenceEquals(focused, this);
        if (wasFocused != _isFocused)
        {
            EnsureCaretVisible();
            RealWindow?.Invalidate();
        }
    }

    public void SetFocus()
    {
        FocusGot?.Invoke(this);
    }

    private void RebuildGlyphOffsets()
    {
        var text = Text ?? string.Empty;
        _glyphOffsets = new float[text.Length + 1];
        _glyphOffsets[0] = 0f;

        if (text.Length == 0)
            return;

        for (int i = 1; i <= text.Length; i++)
        {
            _glyphOffsets[i] = _font.MeasureText(text.AsSpan(0, i));
        }
    }

    private float GetViewWidth()
    {
        return MathF.Max(0f, ActualWidth - PaddingLeft - PaddingRight);
    }

    private void EnsureCaretVisible()
    {
        if (_glyphOffsets.Length == 0) return;

        float viewWidth = GetViewWidth();
        if (viewWidth <= 0f)
        {
            _scrollX = 0f;
            return;
        }

        float caretPos = _glyphOffsets[Math.Clamp(_caretIndex, 0, _glyphOffsets.Length - 1)];
        float totalWidth = _glyphOffsets[^1];

        if (totalWidth <= viewWidth)
        {
            _scrollX = 0f;
            return;
        }

        float visibleLeft = -_scrollX;
        float visibleRight = visibleLeft + viewWidth;

        if (caretPos < visibleLeft)
            _scrollX = -caretPos;
        else if (caretPos > visibleRight)
            _scrollX = -(caretPos - viewWidth);

        float minScrollX = viewWidth - totalWidth;
        _scrollX = Math.Clamp(_scrollX, minScrollX, 0f);
    }

    private int HitTestCaretIndex(float x, float y)
    {
        if (_glyphOffsets.Length <= 1)
            return 0;

        float leftEdge = DrawRect().Left;
        float localX = x - leftEdge;
        float textLocalX = (localX - PaddingLeft) - _scrollX;

        if (textLocalX <= _glyphOffsets[0])
            return 0;

        int last = _glyphOffsets.Length - 1;
        if (textLocalX >= _glyphOffsets[last])
            return last;

        for (int i = 0; i < last; i++)
        {
            float left = _glyphOffsets[i];
            float right = _glyphOffsets[i + 1];
            if (textLocalX <= right)
            {
                float mid = (left + right) * 0.5f;
                return textLocalX < mid ? i : i + 1;
            }
        }

        return last;
    }

    private void OnMouseDown(float x, float y)
    {
        SetFocus();
        CaretIndex = HitTestCaretIndex(x, y);
    }

    private void OnKeyboardPress(IKeyboard keyboard, Key key)
    {
        if (!_isFocused) return;

        var currentText = Text ?? string.Empty;

        switch (key)
        {
            case Key.Left:
                CaretIndex = Math.Max(0, _caretIndex - 1);
                break;

            case Key.Right:
                CaretIndex = Math.Min(currentText.Length, _caretIndex + 1);
                break;

            case Key.Home:
                CaretIndex = 0;
                break;

            case Key.End:
                CaretIndex = currentText.Length;
                break;

            case Key.Backspace:
                if (_caretIndex > 0 && currentText.Length > 0)
                {
                    int removeAt = _caretIndex - 1;
                    var nextText = currentText.Remove(removeAt, 1);
                    _caretIndex = removeAt;
                    SetValue(nextText);
                }
                break;

            case Key.Delete:
                if (_caretIndex < currentText.Length)
                {
                    var nextText = currentText.Remove(_caretIndex, 1);
                    SetValue(nextText);
                }
                break;

            case Key.Enter:
            case Key.KeypadEnter:
                OnEnter?.Invoke(currentText);
                break;
        }
    }

    private void OnKeyboardChar(IKeyboard keyboard, char c)
    {
        if (!_isFocused) return;
        if (char.IsControl(c)) return;

        var currentText = Text ?? string.Empty;
        int safeIndex = Math.Clamp(_caretIndex, 0, currentText.Length);

        bool upper = keyboard.IsKeyPressed(Key.ShiftLeft) || keyboard.IsKeyPressed(Key.ShiftRight);
        string inserted = upper ? new string([c]).ToUpper() : c.ToString();

        var nextText = currentText.Insert(safeIndex, inserted);
        _caretIndex = safeIndex + inserted.Length;
        SetValue(nextText);
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        // Если Label в твоём проекте сам рисует текст, проверь, не дублирует ли он его:
        // при необходимости вынеси отрисовку фона/рамки в DrawSelfBackdrop (как в Button),
        // а здесь рисуй текст со сдвигом _scrollX и курсор через DrawLine.
        float viewWidth = GetViewWidth();
        float clipLeft = PaddingLeft;
        float clipTop = 0f;
        float clipRight = PaddingLeft + viewWidth;
        float clipBottom = MathF.Max(0f, ActualHeight);

        ctx.Save();
        ctx.ClipRect(new SKRect(clipLeft, clipTop, clipRight, clipBottom));

        float originX = PaddingLeft + _scrollX;
        float baselineY = ActualHeight * 0.5f + _font.Size * 0.35f;

        var text = Text ?? string.Empty;
        if (!string.IsNullOrEmpty(text))
        {
            using var paint = new SKPaint { Color = SKColors.White, IsAntialias = true };
            ctx.DrawText(text, originX, baselineY, SKTextAlign.Left, _font, paint);
        }

        if (_isFocused && _glyphOffsets.Length > 0)
        {
            int idx = Math.Clamp(_caretIndex, 0, _glyphOffsets.Length - 1);
            float caretX = MathF.Round(originX + _glyphOffsets[idx]);

            float lineHeight = _font.Spacing > 0 ? _font.Spacing : _font.Size * 1.2f;
            float topY = MathF.Round((ActualHeight - lineHeight) * 0.5f);
            float bottomY = MathF.Round(topY + lineHeight);

            _caretPaint.StrokeWidth = CaretWidth;
            _caretPaint.IsStroke = true;

            ctx.DrawLine(caretX, topY, caretX, bottomY, _caretPaint);
        }

        ctx.Restore();
    }

    public override void Dispose()
    {
        FocusGot -= OnGlobalFocusGot;
        MouseEvents.OnLeftButtonPress -= OnMouseDown;

        if (RealWindow != null)
        {
            RealWindow.KeyboardPress -= OnKeyboardPress;
            RealWindow.KeyboardChar -= OnKeyboardChar;
        }

        _caretPaint.Dispose();
        base.Dispose();
    }
}
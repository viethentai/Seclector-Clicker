using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoClickSelector.UI.Components;
using AutoClickSelector.UI.Themes;

namespace AutoClickSelector.UI.Controls;

public sealed class ThemedComboBox : Control
{
    internal const int PopupInset = 4;

    private const int CornerRadius = 8;
    private const int ArrowAreaWidth = 28;
    private const int ItemHeight = 26;
    private const int MaxVisibleItems = 5;
    private const int ReopenGuardMilliseconds = 200;

    private readonly List<object> items = new();
    private int selectedIndex = -1;
    private ComboPopup? popup;
    private long lastPopupClosedAt;

    // Góc xoay của mũi tên: 90 = chỉ sang trái (đang đóng), 0 = chỉ xuống (đang mở).
    private const float ArrowClosedAngle = 90f;
    private const float ArrowOpenAngle = 0f;
    private float arrowAngle = ArrowClosedAngle;
    private float arrowTargetAngle = ArrowClosedAngle;
    private readonly System.Windows.Forms.Timer arrowTimer = new() { Interval = 15 };

    public ThemedComboBox()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        Cursor = Cursors.Hand;
        Font = UiTheme.Body;
        BackColor = UiTheme.SurfaceAlt;
        ForeColor = UiTheme.TextPrimary;
        TabStop = true;
        Height = 32;

        arrowTimer.Tick += (_, _) => StepArrow();
    }

    private void StepArrow()
    {
        float diff = arrowTargetAngle - arrowAngle;
        if (MathF.Abs(diff) < 0.5f)
        {
            arrowAngle = arrowTargetAngle;
            arrowTimer.Stop();
        }
        else
        {
            arrowAngle += diff * 0.35f;
        }

        Invalidate();
    }

    private void AnimateArrowTo(float target)
    {
        arrowTargetAngle = target;
        arrowTimer.Start();
    }

    public event EventHandler? SelectedIndexChanged;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public List<object> Items => items;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => selectedIndex;
        set
        {
            int next = value < 0 || value >= items.Count ? -1 : value;
            if (next == selectedIndex)
                return;

            selectedIndex = next;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get => selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null;
        set => SelectedIndex = value == null ? -1 : items.IndexOf(value);
    }

    public override Size GetPreferredSize(Size proposedSize) => new(120, 32);

    public void RefreshTheme() => Invalidate();

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnPaintBackground(PaintEventArgs e) =>
        UiTheme.ClearBackdrop(this, e.Graphics);

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (GraphicsPath path = UiDrawing.RoundedRectangle(rect, CornerRadius))
        {
            Color fill = Enabled ? UiTheme.SurfaceAlt : Palette.Mix(UiTheme.SurfaceAlt, UiTheme.Surface, 0.5f);
            Color border = Focused || popup != null ? UiTheme.Accent : UiTheme.Border;
            using (var brush = new SolidBrush(fill))
                g.FillPath(brush, path);
            using (var pen = new Pen(border))
                g.DrawPath(pen, path);
        }

        Color textColor = Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted;
        var textRect = new Rectangle(10, 0, Width - ArrowAreaWidth - 14, Height);
        TextRenderer.DrawText(
            g,
            GetItemText(SelectedItem),
            Font,
            textRect,
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        float cx = Width - ArrowAreaWidth / 2f - 2;
        float cy = Height / 2f;
        PointF[] arrow =
        {
            new(-5, -2.5f),
            new(5, -2.5f),
            new(0, 2.5f)
        };

        // Xoay quanh tâm mũi tên: đang đóng chỉ sang trái, khi mở xoay xuống dưới.
        GraphicsState state = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(arrowAngle);
        using var arrowBrush = new SolidBrush(textColor);
        g.FillPolygon(arrowBrush, arrow);
        g.Restore(state);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button != MouseButtons.Left || !Enabled)
            return;

        if (popup != null)
        {
            popup.Close();
            return;
        }

        if (Environment.TickCount64 - lastPopupClosedAt < ReopenGuardMilliseconds)
            return;

        OpenPopup();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Up:
                if (items.Count > 0)
                    SelectedIndex = Math.Max(0, selectedIndex - 1);
                e.Handled = true;
                break;
            case Keys.Down:
                if (items.Count > 0)
                    SelectedIndex = Math.Min(items.Count - 1, selectedIndex + 1);
                e.Handled = true;
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.F4:
                if (popup != null) popup.Close();
                else OpenPopup();
                e.Handled = true;
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            popup?.Dispose();
            arrowTimer.Dispose();
        }
        base.Dispose(disposing);
    }

    private static string GetItemText(object? item) => item?.ToString() ?? string.Empty;

    private void OpenPopup()
    {
        if (items.Count == 0 || !Enabled)
            return;

        int visible = Math.Min(items.Count, MaxVisibleItems);
        Point anchor = PointToScreen(Point.Empty);
        var closedBounds = new Rectangle(anchor, new Size(Width, Height));
        var openBounds = new Rectangle(
            anchor.X,
            anchor.Y + Height + 2,
            Width,
            visible * ItemHeight + PopupInset * 2);

        var newPopup = new ComboPopup(
            items,
            GetItemText,
            selectedIndex,
            ItemHeight,
            index => SelectedIndex = index);
        newPopup.SetAnimationBounds(closedBounds, openBounds);

        newPopup.FormClosed += (_, _) =>
        {
            WheelRouter.ClearModal(newPopup);
            popup = null;
            lastPopupClosedAt = Environment.TickCount64;
            AnimateArrowTo(ArrowClosedAngle);
            Invalidate();
        };

        popup = newPopup;
        AnimateArrowTo(ArrowOpenAngle);

        WheelRouter.SetModal(newPopup, newPopup.HandleWheel);
        Invalidate();
        newPopup.Show(FindForm());
    }
}

internal sealed class ComboPopup : Form
{
    private const int ScrollBarWidth = 0;
    private const int CornerRadius = 8;
    private const int AnimationMilliseconds = 180;

    private readonly IReadOnlyList<object> items;
    private readonly Func<object?, string> textOf;
    private readonly int selectedIndex;
    private readonly int rowHeight;
    private readonly Action<int> onPick;
    private readonly ThemedScrollBar scrollBar;
    private readonly System.Windows.Forms.Timer animationTimer = new() { Interval = 15 };
    private Rectangle startBounds;
    private Rectangle endBounds;
    private Region? clipRegion;
    private int hoverIndex = -1;
    private long animationStartedAt;

    public ComboPopup(
        IReadOnlyList<object> items,
        Func<object?, string> textOf,
        int selectedIndex,
        int rowHeight,
        Action<int> onPick)
    {
        this.items = items;
        this.textOf = textOf;
        this.selectedIndex = selectedIndex;
        this.rowHeight = rowHeight;
        this.onPick = onPick;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = UiTheme.Surface;
        Font = UiTheme.Body;
        // Chừa viền 1px để thanh cuộn không đè lên đường viền bên phải.
        Padding = new Padding(1);
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                Close();
        };

        // Chừa khoảng trên/dưới bằng bán kính góc để thanh cuộn không che phần cung bo.
        scrollBar = new ThemedScrollBar
        {
            Dock = DockStyle.Right,
            Width = ScrollBarWidth,
            Visible = false,
            Margin = new Padding(0, CornerRadius, 0, CornerRadius)
        };
        scrollBar.ValueChanged += (_, _) => ClearHoverAndRedraw();
        scrollBar.MouseEnter += (_, _) => ClearHoverAndRedraw();
        Controls.Add(scrollBar);
    }

    private int ContentHeight => items.Count * rowHeight + ThemedComboBox.PopupInset * 2;

    /// <summary>Đặt vị trí bắt đầu (đúng bằng ô chọn) và vị trí kết thúc (bảng đã mở đầy đủ).</summary>
    public void SetAnimationBounds(Rectangle start, Rectangle end)
    {
        startBounds = start;
        endBounds = end;
        Bounds = start;
    }

    public void HandleWheel(int delta) => scrollBar.ScrollBy(-delta * rowHeight / 120);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int scrollViewport = Math.Max(1, ClientSize.Height - Padding.Vertical - CornerRadius * 2);
        scrollBar.SetRange(ContentHeight, scrollViewport);
        UpdateClipRegion();
        Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        if (selectedIndex >= 0)
        {
            scrollBar.SetValueSilently(selectedIndex * rowHeight);
        }

        animationStartedAt = Environment.TickCount64;
        animationTimer.Tick += (_, _) => StepAnimation();
        animationTimer.Start();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            animationTimer.Dispose();
            clipRegion?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void StepAnimation()
    {
        float progress = Math.Clamp(
            (Environment.TickCount64 - animationStartedAt) / (float)AnimationMilliseconds,
            0f,
            1f);

        float eased = 1f - MathF.Pow(1f - progress, 3f);
        Bounds = new Rectangle(
            Lerp(startBounds.X, endBounds.X, eased),
            Lerp(startBounds.Y, endBounds.Y, eased),
            Lerp(startBounds.Width, endBounds.Width, eased),
            Lerp(startBounds.Height, endBounds.Height, eased));

        if (progress >= 1f)
        {
            Bounds = endBounds;
            animationTimer.Stop();
        }
    }

    private static int Lerp(int from, int to, float t) => (int)Math.Round(from + (to - from) * t);

    private void UpdateClipRegion()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
            return;

        using GraphicsPath path = UiDrawing.RoundedRectangle(
            new RectangleF(0f, 0f, Width, Height),
            CornerRadius);

        Region? previous = clipRegion;
        clipRegion = new Region(path);
        Region = clipRegion;
        previous?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(UiTheme.Surface);

        int offset = scrollBar.Value;
        int rowWidth = ClientSize.Width - scrollBar.Width - ThemedComboBox.PopupInset * 2;

        for (int index = 0; index < items.Count; index++)
        {
            int y = ThemedComboBox.PopupInset + index * rowHeight - offset;
            if (y + rowHeight < 0 || y > ClientSize.Height)
                continue;

            var row = new Rectangle(ThemedComboBox.PopupInset, y, rowWidth, rowHeight);
            if (index == hoverIndex)
            {
                using GraphicsPath path = UiDrawing.RoundedRectangle(row, 6);
                using var hover = new SolidBrush(UiTheme.SurfaceHover);
                g.FillPath(hover, path);
            }

            Color color = index == selectedIndex ? UiTheme.Accent : UiTheme.TextPrimary;
            var textRect = new Rectangle(row.X + 10, row.Y, row.Width - 14, row.Height);
            TextRenderer.DrawText(
                g,
                textOf(items[index]),
                Font,
                textRect,
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        using GraphicsPath borderPath = UiDrawing.RoundedRectangle(
            new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
            CornerRadius);
        using var border = new Pen(UiTheme.Accent);
        g.DrawPath(border, borderPath);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexAt(e.Location);
        if (index != hoverIndex)
        {
            hoverIndex = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        ClearHoverAndRedraw();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || hoverIndex < 0)
            return;

        int picked = hoverIndex;
        Close();
        onPick(picked);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Close();
    }

    private int IndexAt(Point point)
    {
        if (point.X < 0 || point.X >= ClientSize.Width - scrollBar.Width)
            return -1;
        if (point.Y < ThemedComboBox.PopupInset)
            return -1;

        int y = point.Y - ThemedComboBox.PopupInset + scrollBar.Value;
        int index = y / rowHeight;
        return index < items.Count ? index : -1;
    }

    private void ClearHoverAndRedraw()
    {
        hoverIndex = -1;
        Invalidate();
    }
}

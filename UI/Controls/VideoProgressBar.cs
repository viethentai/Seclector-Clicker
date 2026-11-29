using AutoClickSelector.UI.Themes;

namespace AutoClickSelector.UI.Controls;

/// <summary>
/// Thanh tiến trình video. Kéo hoặc bấm để tua; chỉ phát sự kiện SeekRequested khi thả chuột.
/// </summary>
public sealed class VideoProgressBar : Control
{
    private const int TrackHeight = 6;
    private const int HandleSize = 14;

    private double duration;
    private double position;
    private bool dragging;
    private double dragFraction;

    public VideoProgressBar()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        Height = 26;
        Cursor = Cursors.Hand;
        BackColor = UiTheme.Surface;
    }

    public event Action<double>? SeekRequested;

    public bool Dragging => dragging;

    public void SetPlayback(double durationSeconds, double positionSeconds)
    {
        if (dragging)
            return;

        duration = durationSeconds;
        position = positionSeconds;
        Invalidate();
    }

    private double Fraction =>
        dragging
            ? dragFraction
            : duration > 0 ? Math.Clamp(position / duration, 0, 1) : 0;

    private double FractionAt(int x) =>
        Math.Clamp((x - HandleSize / 2.0) / Math.Max(1, Width - HandleSize), 0, 1);

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.ClearBackdrop(this, e.Graphics);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int trackY = (Height - TrackHeight) / 2;
        var track = new Rectangle(HandleSize / 2, trackY, Math.Max(1, Width - HandleSize), TrackHeight);

        using (var trackBrush = new SolidBrush(UiTheme.Border))
            e.Graphics.FillRectangle(trackBrush, track);

        int fillWidth = (int)Math.Round(track.Width * Fraction);
        if (fillWidth > 0)
        {
            using var fillBrush = new SolidBrush(Enabled ? UiTheme.Accent : UiTheme.TextMuted);
            e.Graphics.FillRectangle(fillBrush, track.X, track.Y, fillWidth, track.Height);
        }

        int handleX = track.X + fillWidth - HandleSize / 2;
        int handleY = (Height - HandleSize) / 2;
        using var handleBrush = new SolidBrush(Enabled ? UiTheme.Accent : UiTheme.TextMuted);
        e.Graphics.FillEllipse(handleBrush, handleX, handleY, HandleSize, HandleSize);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || duration <= 0 || e.Button != MouseButtons.Left)
            return;

        dragging = true;
        dragFraction = FractionAt(e.X);
        Capture = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging)
            return;

        dragFraction = FractionAt(e.X);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging)
            return;

        dragging = false;
        Capture = false;
        double seconds = dragFraction * duration;
        position = seconds;
        Invalidate();
        SeekRequested?.Invoke(seconds);
    }
}

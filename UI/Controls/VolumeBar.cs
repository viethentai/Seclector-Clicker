using AutoClickSelector.UI.Themes;

namespace AutoClickSelector.UI.Controls;

/// <summary>
/// Thanh chỉnh âm lượng video (0 đến 100%). Cập nhật ngay khi người dùng kéo hoặc bấm.
/// </summary>
public sealed class VolumeBar : Control
{
    private const int TrackHeight = 6;
    private const int HandleSize = 14;

    private double volume = 1;
    private bool dragging;
    private double dragVolume;

    public VolumeBar()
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

    /// <summary>Phát ngay khi người dùng bấm hoặc thay đổi mức âm lượng trong lúc kéo.</summary>
    public event Action<double>? VolumeRequested;

    public bool Dragging => dragging;

    public void SetVolume(double value)
    {
        if (dragging)
            return;

        volume = Math.Clamp(value, 0, 1);
        Invalidate();
    }

    private double CurrentValue => dragging ? dragVolume : volume;

    private double ValueAt(int x) =>
        Math.Clamp((x - HandleSize / 2.0) / Math.Max(1, Width - HandleSize), 0, 1);

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.ClearBackdrop(this, e.Graphics);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int trackY = (Height - TrackHeight) / 2;
        var track = new Rectangle(HandleSize / 2, trackY, Math.Max(1, Width - HandleSize), TrackHeight);

        using (var trackBrush = new SolidBrush(UiTheme.Border))
            e.Graphics.FillRectangle(trackBrush, track);

        int fillWidth = (int)Math.Round(track.Width * CurrentValue);
        Color accent = Enabled ? UiTheme.Accent : UiTheme.TextMuted;

        if (fillWidth > 0)
        {
            using var fillBrush = new SolidBrush(accent);
            e.Graphics.FillRectangle(fillBrush, track.X, track.Y, fillWidth, track.Height);
        }

        int handleX = track.X + fillWidth - HandleSize / 2;
        int handleY = (Height - HandleSize) / 2;
        using var handleBrush = new SolidBrush(accent);
        e.Graphics.FillEllipse(handleBrush, handleX, handleY, HandleSize, HandleSize);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
            return;

        dragging = true;
        dragVolume = ValueAt(e.X);
        Capture = true;
        Invalidate();
        VolumeRequested?.Invoke(dragVolume);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging)
            return;

        double nextVolume = ValueAt(e.X);
        if (Math.Abs(nextVolume - dragVolume) < 0.001)
            return;

        dragVolume = nextVolume;
        Invalidate();
        VolumeRequested?.Invoke(dragVolume);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging)
            return;

        double finalVolume = ValueAt(e.X);
        if (Math.Abs(finalVolume - dragVolume) >= 0.001)
        {
            dragVolume = finalVolume;
            VolumeRequested?.Invoke(dragVolume);
        }

        dragging = false;
        Capture = false;
        volume = dragVolume;
        Invalidate();
    }
}

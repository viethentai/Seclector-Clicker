namespace AutoClickSelector.Models;

public sealed class VideoPlaybackState
{
    public double Score { get; set; }

    public double Duration { get; set; }

    public double CurrentTime { get; set; }

    public bool Paused { get; set; }

    public bool Ended { get; set; }

    /// <summary>Số lần sự kiện "ended" đã xảy ra trên trang (đếm từ khi bắt đầu theo dõi).</summary>
    public int EndCount { get; set; }

    public bool HasDuration => Duration > 0 && double.IsFinite(Duration);
}

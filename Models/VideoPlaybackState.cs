namespace AutoClickSelector.Models;

public sealed class VideoPlaybackState
{
    public double Score { get; set; }

    public string MediaType { get; set; } = "video";

    public double Duration { get; set; }

    public double CurrentTime { get; set; }

    public bool Paused { get; set; }

    public bool Ended { get; set; }

    /// <summary>Âm lượng của video trên trang, từ 0 đến 1.</summary>
    public double Volume { get; set; }

    public bool Muted { get; set; }

    /// <summary>Số lần sự kiện "ended" đã xảy ra trên trang (đếm từ khi bắt đầu theo dõi).</summary>
    public int EndCount { get; set; }

    public bool HasDuration => Duration > 0 && double.IsFinite(Duration);
}

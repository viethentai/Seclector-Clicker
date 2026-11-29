namespace AutoClickSelector.Models;

public sealed class VideoPlaybackState
{
    public double Duration { get; set; }

    public double CurrentTime { get; set; }

    public bool Paused { get; set; }

    public bool Ended { get; set; }

    public bool HasDuration => Duration > 0 && double.IsFinite(Duration);
}

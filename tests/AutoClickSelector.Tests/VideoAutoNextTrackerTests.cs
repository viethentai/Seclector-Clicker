using AutoClickSelector.Models;
using AutoClickSelector.Services;
using Xunit;

namespace AutoClickSelector.Tests;

public sealed class VideoAutoNextTrackerTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static VideoPlaybackState Playing(double current, double duration = 120) =>
        new() { Duration = duration, CurrentTime = current, Paused = false, Ended = false };

    [Fact]
    public void ShouldClick_WhenVideoEnded_ReturnsTrue()
    {
        var tracker = new VideoAutoNextTracker();
        var ended = new VideoPlaybackState { Duration = 120, CurrentTime = 120, Ended = true };

        Assert.True(tracker.ShouldClick(ended, Start));
    }

    [Fact]
    public void ShouldClick_WhenPausedAtEnd_ReturnsTrue()
    {
        var tracker = new VideoAutoNextTracker();
        var pausedAtEnd = new VideoPlaybackState { Duration = 120, CurrentTime = 119.8, Paused = true };

        Assert.True(tracker.ShouldClick(pausedAtEnd, Start));
    }

    [Fact]
    public void ShouldClick_WhenPlayingOrPausedMidway_ReturnsFalse()
    {
        var tracker = new VideoAutoNextTracker();

        Assert.False(tracker.ShouldClick(Playing(30), Start));
        Assert.False(tracker.ShouldClick(new VideoPlaybackState { Duration = 120, CurrentTime = 30, Paused = true }, Start));
    }

    [Fact]
    public void ShouldClick_WithoutVideo_ReturnsFalse()
    {
        var tracker = new VideoAutoNextTracker();

        Assert.False(tracker.ShouldClick(null, Start));
        Assert.False(tracker.ShouldClick(new VideoPlaybackState { Duration = 0, Ended = true }, Start));
    }

    [Fact]
    public void ShouldClick_DoesNotRepeatClickWhileSameVideoStillEnded()
    {
        var tracker = new VideoAutoNextTracker();
        var ended = new VideoPlaybackState { Duration = 120, CurrentTime = 120, Ended = true };

        Assert.True(tracker.ShouldClick(ended, Start));
        tracker.MarkClicked(Start);

        Assert.False(tracker.ShouldClick(ended, Start.AddSeconds(1)));
        Assert.False(tracker.ShouldClick(ended, Start.AddSeconds(60)));
    }

    [Fact]
    public void ShouldClick_ReArmsWhenNewVideoStarts()
    {
        var tracker = new VideoAutoNextTracker();
        tracker.MarkClicked(Start);
        Assert.False(tracker.ShouldClick(Playing(0.5), Start.AddSeconds(2)));

        Assert.True(tracker.ShouldClick(new VideoPlaybackState { Duration = 90, CurrentTime = 90, Ended = true }, Start.AddSeconds(20)));
    }

    [Fact]
    public void Reset_ReArmsImmediately()
    {
        var tracker = new VideoAutoNextTracker();
        var ended = new VideoPlaybackState { Duration = 120, CurrentTime = 120, Ended = true };

        tracker.MarkClicked(Start);
        Assert.False(tracker.ShouldClick(ended, Start));

        tracker.Reset();
        Assert.True(tracker.ShouldClick(ended, Start));
    }
}

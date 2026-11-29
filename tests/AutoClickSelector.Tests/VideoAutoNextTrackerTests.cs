using AutoClickSelector.Models;
using AutoClickSelector.Services;
using Xunit;

namespace AutoClickSelector.Tests;

public sealed class VideoAutoNextTrackerTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static VideoPlaybackState Playing(double current, int endCount = 0, double duration = 120) =>
        new() { Duration = duration, CurrentTime = current, Paused = false, Ended = false, EndCount = endCount };

    private static VideoPlaybackState Ended(int endCount = 1, double duration = 120) =>
        new() { Duration = duration, CurrentTime = duration, Paused = true, Ended = true, EndCount = endCount };

    [Fact]
    public void ShouldClick_WhenVideoEnded_ReturnsTrue()
    {
        var tracker = new VideoAutoNextTracker();

        Assert.True(tracker.ShouldClick(Ended(), Start));
    }

    [Fact]
    public void ShouldClick_WhenPausedAtEnd_ReturnsTrue()
    {
        var tracker = new VideoAutoNextTracker();
        var pausedAtEnd = new VideoPlaybackState { Duration = 120, CurrentTime = 119.8, Paused = true };

        Assert.True(tracker.ShouldClick(pausedAtEnd, Start));
    }

    [Fact]
    public void ShouldClick_WhenEndEventFiredButPageAlreadyAdvanced_ReturnsTrue()
    {
        var tracker = new VideoAutoNextTracker();

        Assert.False(tracker.ShouldClick(Playing(30, endCount: 0), Start));
        // Trang đã chuyển sang video mới trước khi poll thấy trạng thái ended, nhưng sự kiện ended đã xảy ra.
        Assert.True(tracker.ShouldClick(Playing(0.5, endCount: 1), Start.AddSeconds(1)));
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
    public void AfterSuccessfulClick_DoesNotRepeatWhileSameVideoStillEnded()
    {
        var tracker = new VideoAutoNextTracker();

        Assert.True(tracker.ShouldClick(Ended(), Start));
        tracker.MarkAttempt(succeeded: true, Start);

        Assert.False(tracker.ShouldClick(Ended(), Start.AddSeconds(1)));
        Assert.False(tracker.ShouldClick(Ended(), Start.AddSeconds(60)));
    }

    [Fact]
    public void AfterFailedClick_RetriesAfterDelay()
    {
        var tracker = new VideoAutoNextTracker();

        Assert.True(tracker.ShouldClick(Ended(), Start));
        tracker.MarkAttempt(succeeded: false, Start);

        Assert.False(tracker.ShouldClick(Ended(), Start.AddSeconds(2)));
        Assert.True(tracker.ShouldClick(Ended(), Start.AddSeconds(6)));
    }

    [Fact]
    public void AfterMaxFailures_WaitsForNewVideo()
    {
        var tracker = new VideoAutoNextTracker();

        tracker.MarkAttempt(succeeded: false, Start);
        tracker.MarkAttempt(succeeded: false, Start.AddSeconds(6));
        tracker.MarkAttempt(succeeded: false, Start.AddSeconds(12));

        Assert.False(tracker.ShouldClick(Ended(), Start.AddSeconds(30)));

        // Video mới bắt đầu, sau đó hết và phải được bấm lại.
        Assert.False(tracker.ShouldClick(Playing(0.5), Start.AddSeconds(31)));
        Assert.True(tracker.ShouldClick(Ended(endCount: 2, duration: 90), Start.AddSeconds(60)));
    }

    [Fact]
    public void Reset_ReArmsImmediately()
    {
        var tracker = new VideoAutoNextTracker();

        tracker.MarkAttempt(succeeded: true, Start);
        Assert.False(tracker.ShouldClick(Ended(), Start));

        tracker.Reset();
        Assert.True(tracker.ShouldClick(Ended(), Start));
    }
}

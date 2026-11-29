using AutoClickSelector.Models;

namespace AutoClickSelector.Services;

/// <summary>
/// Quyết định khi nào video đã hết để bấm Selector chuyển sang video tiếp theo.
///
/// - Video được coi là hết khi: trạng thái ended, có sự kiện ended mới (đếm trên trang),
///   hoặc đang tạm dừng sát cuối. Sự kiện ended giúp bắt được cả trường hợp trang tự
///   chuyển video quá nhanh để poll kịp thấy trạng thái ended.
/// - Sau khi bấm thành công, không bấm lại cho video đó cho đến khi có video mới.
/// - Nếu bấm thất bại, thử lại sau một khoảng ngắn, tối đa số lần nhất định.
/// </summary>
public sealed class VideoAutoNextTracker
{
    private const double EndToleranceSeconds = 0.5;
    private const double NewVideoStartSeconds = 2;
    private const int MaxAttemptsPerVideo = 3;
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RearmAfter = TimeSpan.FromSeconds(15);

    private int lastEndCount = -1;
    private bool waitingForNewVideo;
    private int attempts;
    private DateTime? nextAttemptAt;
    private DateTime? waitingSince;

    public void Reset()
    {
        lastEndCount = -1;
        waitingForNewVideo = false;
        attempts = 0;
        nextAttemptAt = null;
        waitingSince = null;
    }

    public bool ShouldClick(VideoPlaybackState? state, DateTime now)
    {
        if (state is null || !state.HasDuration)
            return false;

        // Luôn cập nhật bộ đếm, kể cả khi không bấm, để sự kiện cũ không kích hoạt về sau.
        bool endEventFired = lastEndCount >= 0 && state.EndCount > lastEndCount;
        lastEndCount = state.EndCount;

        bool finished = state.Ended ||
                        endEventFired ||
                        (state.Paused && state.CurrentTime >= state.Duration - EndToleranceSeconds);

        if (waitingForNewVideo)
        {
            bool newVideoStarted = !state.Ended && state.CurrentTime < NewVideoStartSeconds;
            bool rearmByTimeout = !state.Ended && waitingSince is { } since && now - since >= RearmAfter;

            if (!newVideoStarted && !rearmByTimeout)
                return false;

            waitingForNewVideo = false;
            attempts = 0;
            nextAttemptAt = null;
            waitingSince = null;
        }

        if (!finished)
            return false;

        return nextAttemptAt is not { } next || now >= next;
    }

    public void MarkAttempt(bool succeeded, DateTime now)
    {
        attempts++;

        if (succeeded || attempts >= MaxAttemptsPerVideo)
        {
            waitingForNewVideo = true;
            waitingSince = now;
            nextAttemptAt = null;
        }
        else
        {
            nextAttemptAt = now + RetryAfter;
        }
    }
}

using AutoClickSelector.Models;

namespace AutoClickSelector.Services;

/// <summary>
/// Quyết định khi nào video đã hết để bấm Selector chuyển sang video tiếp theo.
/// Sau mỗi lần bấm, trình theo dõi tạm "khóa" cho đến khi thấy video mới,
/// nên không bấm lặp lại khi video cũ vẫn ở trạng thái đã hết.
/// </summary>
public sealed class VideoAutoNextTracker
{
    private const double EndToleranceSeconds = 0.5;
    private const double NewVideoStartSeconds = 2;
    private static readonly TimeSpan RearmAfter = TimeSpan.FromSeconds(15);

    private bool armed = true;
    private DateTime? clickedAt;

    public void Reset()
    {
        armed = true;
        clickedAt = null;
    }

    public void MarkClicked(DateTime now)
    {
        armed = false;
        clickedAt = now;
    }

    public bool ShouldClick(VideoPlaybackState? state, DateTime now)
    {
        if (state is null || !state.HasDuration)
            return false;

        if (!armed)
        {
            bool newVideoStarted = !state.Ended && state.CurrentTime < NewVideoStartSeconds;
            bool retryTimeElapsed = clickedAt is { } at && now - at >= RearmAfter && !state.Ended;

            if (!newVideoStarted && !retryTimeElapsed)
                return false;

            armed = true;
            clickedAt = null;
        }

        return state.Ended ||
               (state.Paused && state.CurrentTime >= state.Duration - EndToleranceSeconds);
    }
}

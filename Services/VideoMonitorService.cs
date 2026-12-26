using AutoClickSelector.Core;
using AutoClickSelector.Models;
using static AutoClickSelector.Services.TextFormatter;

namespace AutoClickSelector.Services;

/// <summary>
/// Vòng lặp duy nhất theo dõi video trên trang: đọc tiến trình, báo cho giao diện,
/// và bấm Selector khi video hết (nếu được bật). Mọi thao tác điều khiển video
/// (tua, tạm dừng) đi qua đây để không tranh chấp với nhau.
/// </summary>
public sealed class VideoMonitorService
{
    // Khi đang bật tự chuyển, đọc nhanh để phát hiện video hết gần như ngay lập tức (ngang với theo dõi từ khóa).
    private static readonly TimeSpan ActivePollInterval = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan IdlePollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan ReloadSettleDelay = TimeSpan.FromMilliseconds(1500);
    private const int ReloadTimeoutMilliseconds = 30000;

    private readonly BrowserController browser;
    private readonly SemaphoreSlim clickGate;
    private readonly Action<ActivityLevel, string> log;
    private readonly Action<bool> recordClick;
    private readonly Action<VideoPlaybackState?> publishState;
    private readonly Func<bool> autoNextEnabled;
    private readonly Func<string> selectorProvider;
    private readonly Func<int> timeoutProvider;
    private readonly Func<bool> isUserDragging;
    private readonly Func<int> reloadEvery;
    private readonly Action<int> publishWatchedCount;
    private int watchedCount;
    private readonly VideoAutoNextTracker tracker = new();

    // Giữ khi đang có lệnh điều khiển video; vòng lặp không bấm Selector trong lúc đó.
    private readonly SemaphoreSlim commandGate = new(1, 1);

    public VideoMonitorService(
        BrowserController browser,
        SemaphoreSlim clickGate,
        Action<ActivityLevel, string> log,
        Action<bool> recordClick,
        Action<VideoPlaybackState?> publishState,
        Func<bool> autoNextEnabled,
        Func<string> selectorProvider,
        Func<int> timeoutProvider,
        Func<bool> isUserDragging,
        Func<int> reloadEvery,
        Action<int> publishWatchedCount)
    {
        this.browser = browser;
        this.clickGate = clickGate;
        this.log = log;
        this.recordClick = recordClick;
        this.publishState = publishState;
        this.autoNextEnabled = autoNextEnabled;
        this.selectorProvider = selectorProvider;
        this.timeoutProvider = timeoutProvider;
        this.isUserDragging = isUserDragging;
        this.reloadEvery = reloadEvery;
        this.publishWatchedCount = publishWatchedCount;
    }

    public VideoPlaybackState? LastState { get; private set; }

    public void ResetAutoNext()
    {
        tracker.Reset();
        watchedCount = 0;
        publishWatchedCount(0);
    }

    public async Task RunAsync(CancellationToken token)
    {
        while (true)
        {
            try
            {
                await TickAsync(token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                Publish(null);
            }

            try
            {
                await Task.Delay(autoNextEnabled() ? ActivePollInterval : IdlePollInterval, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Chạy một lệnh điều khiển video (tua, tạm dừng) rồi cập nhật trạng thái ngay.</summary>
    public async Task RunCommandAsync(Func<BrowserController, Task<bool>> command)
    {
        if (!commandGate.Wait(0))
            return;

        try
        {
            if (!await command(browser))
                log(ActivityLevel.Warning, Localization.T("Không tìm thấy video để điều khiển trên tab này."));
        }
        catch (Exception exception)
        {
            log(ActivityLevel.Error, Localization.F("Không điều khiển được video: {0}", DescribeError(exception)));
        }
        finally
        {
            commandGate.Release();
        }

        try
        {
            await ProbeAndPublishAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            Publish(null);
        }
    }

    private async Task TickAsync(CancellationToken token)
    {
        // Tiến trình video chỉ được theo dõi khi bật "Tự click Selector khi hết video".
        if (AutomationPauseGate.IsPaused)
            return;

        if (!autoNextEnabled())
        {
            Publish(null);
            return;
        }

        if (isUserDragging())
            return;

        VideoPlaybackState? state = await ProbeAndPublishAsync(token);

        bool videoFinished = tracker.ShouldClick(state, DateTime.UtcNow);
        if (videoFinished && autoNextEnabled() && commandGate.CurrentCount > 0)
            await ClickNextAsync(token);
    }

    private async Task<VideoPlaybackState?> ProbeAndPublishAsync(CancellationToken token)
    {
        if (!browser.IsConnected)
        {
            Publish(null);
            return null;
        }

        VideoPlaybackState? state = await browser.GetVideoStateAsync().WaitAsync(ProbeTimeout, token);
        Publish(state);
        return state;
    }

    private void Publish(VideoPlaybackState? state)
    {
        LastState = state;
        publishState(state);
    }

    private async Task ClickNextAsync(CancellationToken token)
    {
        string selector = selectorProvider().Trim();
        if (string.IsNullOrWhiteSpace(selector))
        {
            log(ActivityLevel.Warning, Localization.T("Video đã hết nhưng chưa có Selector ở mục 2 để chuyển video."));
            tracker.MarkAttempt(false, DateTime.UtcNow);
            return;
        }

        log(ActivityLevel.Process, Localization.T("Video đã hết. Đang bấm Selector để chuyển sang video tiếp theo..."));

        bool succeeded = false;
        await AutomationPauseGate.WaitIfPausedAsync(token);
        await clickGate.WaitAsync(token);
        try
        {
            await browser.ClickVideoSelectorAsync(selector, timeoutProvider(), token);
            succeeded = true;
            watchedCount++;
            publishWatchedCount(watchedCount);
            log(ActivityLevel.Success, Localization.T("Đã bấm Selector khi video hết."));
        }
        catch (SelectorClickException exception)
        {
            log(ActivityLevel.Warning, Localization.F(
                "Chưa bấm được Selector khi video hết. {0} Sẽ thử lại tối đa 3 lần cho video này.",
                exception.Message));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            log(ActivityLevel.Error, Localization.F("Lỗi khi bấm Selector: {0}", DescribeError(exception)));
        }
        finally
        {
            clickGate.Release();
            recordClick(succeeded);
            tracker.MarkAttempt(succeeded, DateTime.UtcNow);
        }

        if (succeeded)
            await ReloadIfDueAsync(token);
    }

    private async Task ReloadIfDueAsync(CancellationToken token)
    {
        int every = reloadEvery();
        if (every <= 0 || watchedCount < every)
            return;

        log(ActivityLevel.Process, Localization.F(
            "Đã xem {0} video, đang tự tải lại trang...", watchedCount));

        // Chờ trang chuyển sang video mới trước khi tải lại.
        await Task.Delay(ReloadSettleDelay, token);

        await clickGate.WaitAsync(token);
        try
        {
            await browser.ReloadPageAsync(ReloadTimeoutMilliseconds);
            log(ActivityLevel.Success, Localization.T("Đã tự tải lại trang."));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            log(ActivityLevel.Error, Localization.F("Không tải lại được trang: {0}", DescribeError(exception)));
        }
        finally
        {
            clickGate.Release();
            watchedCount = 0;
            publishWatchedCount(0);
        }
    }
}

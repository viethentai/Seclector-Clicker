using AutoClickSelector.Models;
using AutoClickSelector.Services;
using Microsoft.Playwright;

namespace AutoClickSelector.Core;

public sealed partial class BrowserController
{
    /// <summary>
    /// Chọn media đang hoạt động trong một frame: ưu tiên media đang phát và có thời lượng,
    /// sau đó mới xét mức độ hiển thị và diện tích. Điều này hỗ trợ audio ẩn của bài đăng ảnh.
    /// </summary>
    private const string PickMediaFunction = """
        const pickMedia = () => {
          // Giữ nguyên media đã chọn khi người dùng tạm dừng. Nếu không ghim,
          // audio bị pause sẽ mất ưu tiên và ứng dụng có thể nhảy sang video kế tiếp.
          const pinned = window.__acsSelectedMedia;
          if (pinned && pinned.isConnected && isFinite(pinned.duration) && pinned.duration > 0) {
            return { el: pinned, score: 2e12 };
          }

          let best = null;
          let bestScore = -1;
          for (const v of document.querySelectorAll('video, audio')) {
            if (!(v.readyState > 0 || v.currentSrc)) continue;
            const r = v.getBoundingClientRect();
            const cs = getComputedStyle(v);
            const visible = r.width > 0 && r.height > 0 && cs.visibility !== 'hidden' && cs.display !== 'none';
            const inView = visible && r.bottom > 0 && r.right > 0 && r.top < innerHeight && r.left < innerWidth;
            const playing = !v.paused && !v.ended;
            const hasDuration = isFinite(v.duration) && v.duration > 0;
            const score = (playing ? 1e12 : 0) + (hasDuration ? 1e10 : 0) +
              (inView ? 1e8 : 0) + (visible ? 1e7 : 0) + Math.min(r.width * r.height, 999999);
            if (score > bestScore) { best = v; bestScore = score; }
          }
          if (best) window.__acsSelectedMedia = best;
          return best ? { el: best, score: bestScore } : null;
        };
        """;

    private const string ProbeScript =
        "() => {" + @"
          if (!window.__acsHooked) {
            window.__acsHooked = true;
            window.__acsEnds = 0;
            document.addEventListener('ended', (e) => {
              if (e.target instanceof HTMLMediaElement) window.__acsEnds++;
            }, true);
          }
          " + PickMediaFunction + @"
          const hit = pickMedia();
          if (!hit) return null;
          const v = hit.el;
          return {
            score: hit.score,
            duration: isFinite(v.duration) ? v.duration : 0,
            currentTime: v.currentTime || 0,
            paused: v.paused,
            ended: v.ended,
            endCount: window.__acsEnds || 0,
            mediaType: v.tagName.toLowerCase(),
            volume: v.volume,
            muted: v.muted
          };
        }";

    private const string PlayVideoScript =
        "(play) => {" + PickMediaFunction + @"
          const hit = pickMedia();
          if (!hit) return false;
          const v = hit.el;
          if (play) {
            const p = v.play();
            if (p && p.catch) p.catch(() => {});
          } else {
            v.pause();
          }
          return true;
        }";

    private const string SeekVideoScript =
        "(seconds) => {" + PickMediaFunction + @"
          const hit = pickMedia();
          if (!hit) return false;
          const v = hit.el;
          const max = isFinite(v.duration) && v.duration > 0 ? v.duration : seconds;
          v.currentTime = Math.max(0, Math.min(seconds, max));
          return true;
        }";

    private const string SelectorProbeScript = @"(selector) => {
          try {
            const all = Array.from(document.querySelectorAll(selector));
            const visible = all.filter((e) => {
              const r = e.getBoundingClientRect();
              const cs = getComputedStyle(e);
              return r.width > 0 && r.height > 0 && cs.visibility !== 'hidden' && cs.display !== 'none';
            });
            return {
              total: all.length,
              visible: visible.length,
              disabled: visible.filter((e) => e.disabled === true).length,
              error: null
            };
          } catch (e) {
            return { total: 0, visible: 0, disabled: 0, error: String(e && e.message ? e.message : e) };
          }
        }";

    private const string JsClickScript = @"(selector) => {
          const el = Array.from(document.querySelectorAll(selector)).find((e) => {
            const r = e.getBoundingClientRect();
            const cs = getComputedStyle(e);
            return r.width > 0 && r.height > 0 && cs.visibility !== 'hidden' && cs.display !== 'none';
          });
          if (!el) return false;
          el.click();
          return true;
        }";

    /// <summary>
    /// Đọc trạng thái video "đúng" trên toàn trang (duyệt mọi frame, chọn frame có điểm cao nhất).
    /// Trả về null nếu không có video nào.
    /// </summary>
    public async Task<VideoPlaybackState?> GetVideoStateAsync()
    {
        IPage currentPage = RequireSelectedPage();

        // Dò tất cả frame song song để độ trễ bằng frame chậm nhất, không cộng dồn theo số frame.
        Task<(IFrame Frame, VideoPlaybackState? State)>[] probes = currentPage.Frames
            .Select(ProbeFrameAsync)
            .ToArray();

        (IFrame Frame, VideoPlaybackState? State)[] results = await Task.WhenAll(probes);

        VideoPlaybackState? best = null;
        IFrame? bestFrame = null;

        foreach ((IFrame frame, VideoPlaybackState? state) in results)
        {
            if (state != null && (best == null || state.Score > best.Score))
            {
                best = state;
                bestFrame = frame;
            }
        }

        lastVideoFrame = bestFrame;
        return best;
    }

    private static async Task<(IFrame Frame, VideoPlaybackState? State)> ProbeFrameAsync(IFrame frame)
    {
        try
        {
            VideoPlaybackState? state = await frame.EvaluateAsync<VideoPlaybackState?>(ProbeScript);
            return (frame, state);
        }
        catch (PlaywrightException)
        {
            // Frame có thể đang điều hướng hoặc đã bị gỡ; coi như không có video.
            return (frame, null);
        }
    }

    private IFrame? lastVideoFrame;

    private const string SetVolumeScript =
        "(volume) => {" + PickMediaFunction + @"
          const hit = pickMedia();
          if (!hit) return false;
          hit.el.volume = Math.max(0, Math.min(1, volume));
          return true;
        }";

    private const string SetMutedScript =
        "(muted) => {" + PickMediaFunction + @"
          const hit = pickMedia();
          if (!hit) return false;
          hit.el.muted = muted;
          return true;
        }";

    public Task<bool> SetVideoVolumeAsync(double volume) =>
        RunOnCurrentVideoAsync(SetVolumeScript, Math.Clamp(volume, 0, 1));

    public Task<bool> SetVideoMutedAsync(bool muted) =>
        RunOnCurrentVideoAsync(SetMutedScript, muted);

    public Task<bool> SetVideoPlaybackAsync(bool play) =>
        RunOnCurrentVideoAsync(PlayVideoScript, play);

    public async Task ReloadPageAsync(int timeoutMilliseconds)
    {
        IPage currentPage = RequireSelectedPage();
        await currentPage.ReloadAsync(new PageReloadOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = Math.Clamp(timeoutMilliseconds, 1000, 60000)
        });
    }

    public Task<bool> SeekVideoAsync(double seconds) =>
        RunOnCurrentVideoAsync(SeekVideoScript, Math.Max(0, seconds));

    private async Task<bool> RunOnCurrentVideoAsync(string script, object argument)
    {
        // Luôn chọn lại frame ngay trước khi điều khiển để không tác động nhầm video.
        await GetVideoStateAsync();
        IFrame? frame = lastVideoFrame;
        if (frame == null)
            return false;

        try
        {
            return await frame.EvaluateAsync<bool>(script, argument);
        }
        catch (PlaywrightException)
        {
            return false;
        }
    }

    /// <summary>
    /// Bấm Selector để chuyển video. Dùng locator chỉ lấy phần tử hiển thị, thử lại trong
    /// thời gian chờ, và nếu Playwright không bấm được thì bấm bằng JavaScript như phương án dự phòng.
    /// </summary>
    public async Task ClickVideoSelectorAsync(
        string selector,
        int timeoutMilliseconds,
        CancellationToken cancellationToken = default)
    {
        IPage currentPage = RequireSelectedPage();

        if (string.IsNullOrWhiteSpace(selector))
            throw new ArgumentException(Localization.T("CSS Selector không được để trống."));

        int timeout = Math.Max(500, timeoutMilliseconds);
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeout);
        string? lastClickError = null;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                ILocator target = currentPage.Locator(selector)
                    .Filter(new LocatorFilterOptions { Visible = true })
                    .First;

                await target.ClickAsync(new LocatorClickOptions { Timeout = 1500 });
                await ClearTrackedMediaAsync(currentPage);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                lastClickError = exception.Message;
            }

            if (await TryClickWithScriptAsync(currentPage, selector))
            {
                await ClearTrackedMediaAsync(currentPage);
                return;
            }

            if (DateTime.UtcNow >= deadline)
                break;

            await Task.Delay(250, cancellationToken);
        }

        SelectorProbe probe = await ProbeSelectorAsync(currentPage, selector);
        throw new SelectorClickException(SelectorDiagnosis.Describe(
            probe.Total,
            probe.Visible,
            probe.Disabled,
            probe.Error,
            lastClickError));
    }

    public sealed class SelectorProbe
    {
        public int Total { get; set; }

        public int Visible { get; set; }

        public int Disabled { get; set; }

        public string? Error { get; set; }
    }

    private static async Task<SelectorProbe> ProbeSelectorAsync(IPage page, string selector)
    {
        var sum = new SelectorProbe();

        foreach (IFrame frame in page.Frames)
        {
            try
            {
                SelectorProbe? part = await frame.EvaluateAsync<SelectorProbe?>(SelectorProbeScript, selector);
                if (part == null)
                    continue;

                if (part.Error != null)
                    sum.Error ??= part.Error;

                sum.Total += part.Total;
                sum.Visible += part.Visible;
                sum.Disabled += part.Disabled;
            }
            catch (PlaywrightException)
            {
            }
        }

        return sum;
    }

    private static async Task ClearTrackedMediaAsync(IPage page)
    {
        foreach (IFrame frame in page.Frames)
        {
            try
            {
                await frame.EvaluateAsync("() => { window.__acsSelectedMedia = null; }");
            }
            catch (PlaywrightException)
            {
            }
        }
    }

    private static async Task<bool> TryClickWithScriptAsync(IPage page, string selector)
    {
        foreach (IFrame frame in page.Frames)
        {
            try
            {
                if (await frame.EvaluateAsync<bool>(JsClickScript, selector))
                    return true;
            }
            catch (PlaywrightException)
            {
            }
        }

        return false;
    }
}

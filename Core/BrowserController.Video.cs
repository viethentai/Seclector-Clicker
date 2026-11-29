using AutoClickSelector.Models;
using Microsoft.Playwright;

namespace AutoClickSelector.Core;

public sealed partial class BrowserController
{
    private const string PickVideoScript = """
        const videos = Array.from(document.querySelectorAll('video'));
        let best = null;
        let bestArea = -1;
        for (const v of videos) {
          const hasMedia = v.readyState > 0 || !!v.currentSrc || (isFinite(v.duration) && v.duration > 0);
          if (!hasMedia) continue;
          const r = v.getBoundingClientRect();
          const area = r.width * r.height;
          if (area > bestArea) { best = v; bestArea = area; }
        }
        """;

    private const string VideoStateScript =
        "() => {" + PickVideoScript + @"
          if (!best) return null;
          return {
            duration: isFinite(best.duration) ? best.duration : 0,
            currentTime: best.currentTime || 0,
            paused: best.paused,
            ended: best.ended
          };
        }";

    private const string PlayVideoScript =
        "(play) => {" + PickVideoScript + @"
          if (!best) return false;
          if (play) {
            const p = best.play();
            if (p && p.catch) p.catch(() => {});
          } else {
            best.pause();
          }
          return true;
        }";

    private const string SeekVideoScript =
        "(seconds) => {" + PickVideoScript + @"
          if (!best) return false;
          const max = isFinite(best.duration) && best.duration > 0 ? best.duration : seconds;
          best.currentTime = Math.max(0, Math.min(seconds, max));
          return true;
        }";

    /// <summary>
    /// Đọc trạng thái video lớn nhất đang có media trên trang (kể cả trong iframe).
    /// Trả về null nếu không có video nào.
    /// </summary>
    public async Task<VideoPlaybackState?> GetVideoStateAsync()
    {
        IPage currentPage = RequireSelectedPage();

        foreach (IFrame frame in currentPage.Frames)
        {
            try
            {
                VideoPlaybackState? state = await frame.EvaluateAsync<VideoPlaybackState?>(VideoStateScript);
                if (state != null)
                    return state;
            }
            catch (PlaywrightException)
            {
                // Frame có thể đã bị gỡ hoặc đang điều hướng; thử frame khác.
            }
        }

        return null;
    }

    public Task<bool> SetVideoPlaybackAsync(bool play) =>
        EvaluateOnVideoAsync(PlayVideoScript, play);

    public Task<bool> SeekVideoAsync(double seconds) =>
        EvaluateOnVideoAsync(SeekVideoScript, Math.Max(0, seconds));

    private async Task<bool> EvaluateOnVideoAsync(string script, object argument)
    {
        IPage currentPage = RequireSelectedPage();

        foreach (IFrame frame in currentPage.Frames)
        {
            try
            {
                if (await frame.EvaluateAsync<bool>(script, argument))
                    return true;
            }
            catch (PlaywrightException)
            {
            }
        }

        return false;
    }
}

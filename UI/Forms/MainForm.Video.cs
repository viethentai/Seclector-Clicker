using AutoClickSelector.Core;
using AutoClickSelector.Models;
using AutoClickSelector.Services;
using AutoClickSelector.UI.Components;
using AutoClickSelector.UI.Controls;
using AutoClickSelector.UI.Themes;
using static AutoClickSelector.Services.TextFormatter;

namespace AutoClickSelector.UI.Forms;

public sealed partial class MainForm
{
    private const int VideoSkipSeconds = 10;
    private static readonly TimeSpan VideoProbeTimeout = TimeSpan.FromSeconds(4);

    private readonly System.Windows.Forms.Timer videoTimer = new() { Interval = 1000 };
    private readonly VideoAutoNextTracker videoAutoNext = new();

    private VideoPlaybackState? lastVideoState;
    private bool videoPollInFlight;
    private bool videoCommandInFlight;

    private ToggleSwitch toggleAutoNextVideo = null!;
    private VideoProgressBar videoProgress = null!;
    private Label lblVideoState = null!;
    private Label lblVideoTime = null!;
    private ThemedButton btnVideoBack = null!;
    private ThemedButton btnVideoPlayPause = null!;
    private ThemedButton btnVideoForward = null!;

    private void BuildVideoSection(SectionCard card)
    {
        card.AddRow(CreateHint("Video đang phát trên tab đã chọn: xem tiến trình, tua, tạm dừng, tiếp tục"));

        lblVideoState = CreateLabel(string.Empty, UiTheme.Body, UiTheme.TextMuted, 4);
        card.AddRow(lblVideoState);

        videoProgress = new VideoProgressBar { Enabled = false };
        videoProgress.SeekRequested += seconds =>
            _ = RunVideoCommandAsync(() => browser.SeekVideoAsync(seconds));
        card.AddRow(videoProgress);

        lblVideoTime = new Label
        {
            Text = "00:00 / 00:00",
            Font = UiTheme.Small,
            ForeColor = UiTheme.TextMuted,
            BackColor = Color.Transparent,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };
        card.AddRow(lblVideoTime);

        btnVideoBack = CreateButton($"-{VideoSkipSeconds}s", ButtonVariant.Secondary, BtnVideoBack_Click);
        btnVideoPlayPause = CreateButton("Tạm dừng", ButtonVariant.Primary, BtnVideoPlayPause_Click);
        btnVideoForward = CreateButton($"+{VideoSkipSeconds}s", ButtonVariant.Secondary, BtnVideoForward_Click);
        card.AddInline(btnVideoBack, btnVideoPlayPause, btnVideoForward);

        toggleAutoNextVideo = new ToggleSwitch
        {
            Text = Localization.T("Tự click Selector khi hết video"),
            Tag = "Tự click Selector khi hết video",
            BackColor = UiTheme.Surface
        };
        toggleAutoNextVideo.Checked = SettingsStore.Current.AutoNextVideo;
        toggleAutoNextVideo.CheckedChanged += (_, _) =>
        {
            videoAutoNext.Reset();
            SaveSettings(settings => settings.AutoNextVideo = toggleAutoNextVideo.Checked);
        };
        card.AddRow(toggleAutoNextVideo);

        card.AddRow(CreateHint(
            "Phím tắt khi không đang gõ chữ: Space tạm dừng/tiếp tục, ← và → tua 10 giây. " +
            "Khi video hết, ứng dụng bấm Selector ở mục 2 để sang video mới."), 0);

        UpdateVideoPanel(null);
    }

    private bool TryHandleVideoKey(KeyEventArgs e)
    {
        if (e.Modifiers != Keys.None)
            return false;

        // Không chặn phím khi người dùng đang gõ trong ô nhập, ô số hoặc danh sách chọn.
        if (ActiveControl is RoundedTextBox or ThemedNumericBox or ThemedComboBox)
            return false;

        switch (e.KeyCode)
        {
            case Keys.Space when btnVideoPlayPause.Enabled:
                btnVideoPlayPause.PerformClick();
                break;
            case Keys.Left when btnVideoBack.Enabled:
                btnVideoBack.PerformClick();
                break;
            case Keys.Right when btnVideoForward.Enabled:
                btnVideoForward.PerformClick();
                break;
            default:
                return false;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
        return true;
    }

    private void InitializeVideoTimer()
    {
        videoTimer.Tick += VideoTimer_Tick;
        videoTimer.Start();
    }

    private async void VideoTimer_Tick(object? sender, EventArgs e) => await PollVideoAsync();

    private async Task PollVideoAsync()
    {
        if (videoPollInFlight || videoProgress.Dragging)
            return;

        if (!browser.IsConnected)
        {
            lastVideoState = null;
            UpdateVideoPanel(null);
            return;
        }

        videoPollInFlight = true;
        try
        {
            VideoPlaybackState? state = await browser.GetVideoStateAsync().WaitAsync(VideoProbeTimeout);
            lastVideoState = state;
            UpdateVideoPanel(state);

            // Luôn gọi ShouldClick để theo dõi sự kiện kết thúc, kể cả khi công tắc đang tắt.
            bool videoFinished = videoAutoNext.ShouldClick(state, DateTime.UtcNow);
            if (videoFinished && toggleAutoNextVideo.Checked && !videoCommandInFlight)
                await ClickSelectorForNextVideoAsync();
        }
        catch (Exception)
        {
            lastVideoState = null;
            UpdateVideoPanel(null);
        }
        finally
        {
            videoPollInFlight = false;
        }
    }

    private void UpdateVideoPanel(VideoPlaybackState? state)
    {
        bool available = state?.HasDuration == true;

        videoProgress.Enabled = available;
        btnVideoBack.Enabled = available;
        btnVideoForward.Enabled = available;
        btnVideoPlayPause.Enabled = available;

        if (!available || state is null)
        {
            videoProgress.SetPlayback(0, 0);
            lblVideoTime.Text = "00:00 / 00:00";
            SetVideoStateLabel("Không thấy video đang phát trên tab này.", UiTheme.TextMuted);
            SetPlayPauseText("Tạm dừng");
            return;
        }

        videoProgress.SetPlayback(state.Duration, state.CurrentTime);
        lblVideoTime.Text = $"{FormatVideoTime(state.CurrentTime)} / {FormatVideoTime(state.Duration)}";

        if (state.Ended)
            SetVideoStateLabel("Video đã hết", UiTheme.Warning);
        else if (state.Paused)
            SetVideoStateLabel("Đang tạm dừng", UiTheme.TextMuted);
        else
            SetVideoStateLabel("Đang phát", UiTheme.Success);

        SetPlayPauseText(state.Paused ? "Tiếp tục" : "Tạm dừng");
    }

    private void SetVideoStateLabel(string key, Color color)
    {
        lblVideoState.Tag = key;
        lblVideoState.Text = Localization.T(key);
        lblVideoState.ForeColor = color;
    }

    private void SetPlayPauseText(string key)
    {
        btnVideoPlayPause.Tag = key;
        btnVideoPlayPause.Text = Localization.T(key);
    }

    private void BtnVideoPlayPause_Click(object? sender, EventArgs e)
    {
        if (lastVideoState is null)
            return;

        bool play = lastVideoState.Paused;
        _ = RunVideoCommandAsync(() => browser.SetVideoPlaybackAsync(play));
    }

    private void BtnVideoBack_Click(object? sender, EventArgs e)
    {
        if (lastVideoState is null)
            return;

        double target = lastVideoState.CurrentTime - VideoSkipSeconds;
        _ = RunVideoCommandAsync(() => browser.SeekVideoAsync(target));
    }

    private void BtnVideoForward_Click(object? sender, EventArgs e)
    {
        if (lastVideoState is null)
            return;

        double target = lastVideoState.CurrentTime + VideoSkipSeconds;
        _ = RunVideoCommandAsync(() => browser.SeekVideoAsync(target));
    }

    private async Task RunVideoCommandAsync(Func<Task<bool>> command)
    {
        if (videoCommandInFlight)
            return;

        videoCommandInFlight = true;
        try
        {
            if (!await command())
                Log(ActivityLevel.Warning, Localization.T("Không tìm thấy video để điều khiển trên tab này."));
        }
        catch (Exception exception)
        {
            Log(ActivityLevel.Error, Localization.F("Không điều khiển được video: {0}", DescribeError(exception)));
        }
        finally
        {
            videoCommandInFlight = false;
        }

        await PollVideoAsync();
    }

    private async Task ClickSelectorForNextVideoAsync()
    {
        string selector = txtSelector.Text.Trim();
        if (string.IsNullOrWhiteSpace(selector))
        {
            Log(ActivityLevel.Warning, Localization.T("Video đã hết nhưng chưa có Selector ở mục 2 để chuyển video."));
            videoAutoNext.MarkAttempt(false, DateTime.UtcNow);
            return;
        }

        int timeoutMilliseconds = (int)(numWaitTimeout.Value * 1000);
        Log(ActivityLevel.Process, Localization.T("Video đã hết. Đang bấm Selector để chuyển sang video tiếp theo..."));

        bool succeeded = false;
        await clickGate.WaitAsync();
        try
        {
            await browser.ClickVideoSelectorAsync(selector, timeoutMilliseconds);
            succeeded = true;
            Log(ActivityLevel.Success, Localization.T("Đã bấm Selector khi video hết."));
        }
        catch (SelectorClickException exception)
        {
            Log(ActivityLevel.Warning, Localization.F(
                "Chưa bấm được Selector khi video hết. {0} Sẽ thử lại tối đa 3 lần cho video này.",
                exception.Message));
        }
        catch (Exception exception)
        {
            Log(ActivityLevel.Error, Localization.F("Lỗi khi bấm Selector: {0}", DescribeError(exception)));
        }
        finally
        {
            clickGate.Release();
            RecordClick(succeeded);
            videoAutoNext.MarkAttempt(succeeded, DateTime.UtcNow);
        }
    }
}

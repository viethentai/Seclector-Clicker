using AutoClickSelector.Models;
using AutoClickSelector.Services;
using AutoClickSelector.UI.Components;
using AutoClickSelector.UI.Controls;
using AutoClickSelector.UI.Themes;
using static AutoClickSelector.Services.TextFormatter;
using AutoClickSelector.Core;

namespace AutoClickSelector.UI.Forms;

public sealed partial class MainForm
{
    private const int VideoSkipSeconds = 10;

    private readonly CancellationTokenSource videoMonitorCancellation = new();

    private VideoPlaybackState? lastVideoState;

    private ToggleSwitch toggleAutoNextVideo = null!;
    private ThemedNumericBox numAutoReload = null!;
    private Label lblVideoCounter = null!;
    private VideoProgressBar videoProgress = null!;
    private Label lblVideoState = null!;
    private Label lblVideoTime = null!;
    private ThemedButton btnVideoBack = null!;
    private ThemedButton btnVideoPlayPause = null!;
    private ThemedButton btnVideoForward = null!;
    private VolumeBar volumeBar = null!;
    private ThemedButton btnMute = null!;

    private SectionCard BuildVideoCard()
    {
        var card = new SectionCard("5. Click khi hết video");
        BuildVideoSection(card);
        return card;
    }

    private void BuildVideoSection(SectionCard card)
    {
        toggleAutoNextVideo = new ToggleSwitch
        {
            Text = Localization.T("Tự click Selector khi hết video"),
            Tag = "Tự click Selector khi hết video",
            BackColor = UiTheme.Surface
        };
        toggleAutoNextVideo.Checked = SettingsStore.Current.AutoNextVideo;
        toggleAutoNextVideo.CheckedChanged += (_, _) =>
        {
            videoMonitor.ResetAutoNext();
            SaveSettings(settings => settings.AutoNextVideo = toggleAutoNextVideo.Checked);
            UpdateVideoPanel(null);
        };
        card.AddRow(toggleAutoNextVideo);

        numAutoReload = CreateNumeric(minimum: 0m, maximum: 9999m,
            value: Math.Max(0, SettingsStore.Current.AutoReloadEveryVideos), increment: 1m, decimalPlaces: 0);
        numAutoReload.ValueChanged += (_, _) =>
        {
            SaveSettings(settings => settings.AutoReloadEveryVideos = (int)numAutoReload.Value);
            UpdateCounterLabel(videoWatchedCount);
        };
        card.AddRow(numAutoReload);

        lblVideoCounter = new Label
        {
            Font = UiTheme.Small,
            ForeColor = UiTheme.TextMuted,
            BackColor = Color.Transparent,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };
        card.AddRow(lblVideoCounter);
        UpdateCounterLabel(0);

        lblVideoState = CreateLabel(string.Empty, UiTheme.Body, UiTheme.TextMuted, 4);
        card.AddRow(lblVideoState);

        videoProgress = new VideoProgressBar { Enabled = false };
        videoProgress.SeekRequested += seconds =>
            _ = videoMonitor.RunCommandAsync(browser => browser.SeekVideoAsync(seconds));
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

        volumeBar = new VolumeBar { Enabled = false };
        volumeBar.VolumeRequested += value =>
            _ = videoMonitor.RunCommandAsync(browser => browser.SetVideoVolumeAsync(value));

        btnMute = CreateButton("Tắt âm", ButtonVariant.Secondary, BtnMute_Click);
        btnMute.Enabled = false;
        card.AddRow(CreateSideButtonRow(volumeBar, btnMute, 96));

        UpdateVideoPanel(null);
    }

    private void StartVideoMonitor()
    {
        _ = videoMonitor.RunAsync(videoMonitorCancellation.Token);
    }

    private void StopVideoMonitor()
    {
        videoMonitorCancellation.Cancel();
    }

    private int videoWatchedCount;

    private void OnWatchedCountChanged(int count)
    {
        videoWatchedCount = count;
        UpdateCounterLabel(count);
    }

    private void UpdateCounterLabel(int count)
    {
        if (lblVideoCounter is null)
            return;

        int every = (int)numAutoReload.Value;
        lblVideoCounter.Text = every > 0
            ? Localization.F("Đã xem: {0} / {1} video", count, every)
            : Localization.F("Đã xem: {0} video", count);
    }

    private void OnVideoStateChanged(VideoPlaybackState? state)
    {
        lastVideoState = state;
        UpdateVideoPanel(state);
    }

    private void UpdateVideoPanel(VideoPlaybackState? state)
    {
        bool monitoring = toggleAutoNextVideo.Checked;
        bool available = monitoring && state?.HasDuration == true;

        videoProgress.Enabled = available;
        btnVideoBack.Enabled = available;
        btnVideoForward.Enabled = available;
        btnVideoPlayPause.Enabled = available;
        volumeBar.Enabled = available;
        btnMute.Enabled = available;

        if (available && state is not null)
        {
            if (!volumeBar.Dragging)
                volumeBar.SetVolume(state.Volume);
            SetMuteText(state.Muted);
        }
        else
        {
            SetMuteText(false);
        }

        if (!monitoring)
        {
            videoProgress.SetPlayback(0, 0);
            lblVideoTime.Text = "00:00 / 00:00";
            SetVideoStateLabel("Bật \"Tự click Selector khi hết video\" để theo dõi tiến trình.", UiTheme.TextMuted);
            SetPlayPauseText("Tạm dừng");
            return;
        }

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
            SetVideoStateLabel(state.MediaType == "audio" ? "Nhạc đã hết" : "Video đã hết", UiTheme.Warning);
        else if (state.Paused)
            SetVideoStateLabel(state.MediaType == "audio" ? "Nhạc đang tạm dừng" : "Đang tạm dừng", UiTheme.TextMuted);
        else
            SetVideoStateLabel(state.MediaType == "audio" ? "Đang phát nhạc cùng ảnh" : "Đang phát video", UiTheme.Success);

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
        AutomationPauseGate.IsPaused = !play;
        Log(ActivityLevel.Info, Localization.T(play
            ? "Đã tiếp tục phát và bật lại toàn bộ chức năng click."
            : "Đã tạm dừng phát và tạm dừng toàn bộ chức năng click."));
        _ = videoMonitor.RunCommandAsync(browser => browser.SetVideoPlaybackAsync(play));
    }

    private void SetMuteText(bool muted)
    {
        string key = muted ? "Bật âm" : "Tắt âm";
        btnMute.Tag = key;
        btnMute.Text = Localization.T(key);
    }

    private void BtnMute_Click(object? sender, EventArgs e)
    {
        if (lastVideoState is null)
            return;

        bool muted = !lastVideoState.Muted;
        _ = videoMonitor.RunCommandAsync(browser => browser.SetVideoMutedAsync(muted));
    }

    private void BtnVideoBack_Click(object? sender, EventArgs e)
    {
        if (lastVideoState is null)
            return;

        double target = lastVideoState.CurrentTime - VideoSkipSeconds;
        _ = videoMonitor.RunCommandAsync(browser => browser.SeekVideoAsync(target));
    }

    private void BtnVideoForward_Click(object? sender, EventArgs e)
    {
        if (lastVideoState is null)
            return;

        double target = lastVideoState.CurrentTime + VideoSkipSeconds;
        _ = videoMonitor.RunCommandAsync(browser => browser.SeekVideoAsync(target));
    }
}

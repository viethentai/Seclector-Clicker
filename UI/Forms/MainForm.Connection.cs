using AutoClickSelector.Models;
using AutoClickSelector.UI.Controls;
using static AutoClickSelector.Services.TextFormatter;
using AutoClickSelector.Services;

namespace AutoClickSelector.UI.Forms;

public sealed partial class MainForm
{
    private ThemedButton btnDisconnectBrowser = null!;

    private void BtnDisconnectBrowser_Click(object? sender, EventArgs e)
    {
        if (!browser.IsBrowserConnected)
        {
            Log(ActivityLevel.Info, Localization.T("Chưa kết nối với trình duyệt nào."));
            return;
        }

        if (IsBusy)
        {
            // Yêu cầu dừng các vòng lặp đang chạy trước; người dùng bấm lại sau khi chúng dừng.
            autoClickCancellation?.Cancel();
            keywordCancellation?.Cancel();
            manualClickCancellation?.Cancel();
            Log(ActivityLevel.Warning, Localization.T(
                "Đang có thao tác chạy nên chưa hủy inject được. Đã yêu cầu dừng; hãy bấm Hủy inject lại sau khi thao tác dừng."));
            return;
        }

        StartTrackedBrowserOperation(DisconnectBrowserAsync);
    }

    private async Task DisconnectBrowserAsync()
    {
        try
        {
            await browser.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (Exception exception)
        {
            Log(ActivityLevel.Error, Localization.F("Không ngắt kết nối hoàn toàn: {0}", DescribeError(exception)));
        }

        cmbTabs.Items.Clear();
        UpdateConnectionStatus();
        UpdateControlStates();
        Log(ActivityLevel.Success, Localization.T(
            "Đã hủy inject: ngắt kết nối với trình duyệt. Trình duyệt vẫn đang mở; bấm Quét tab để kết nối lại."));
    }
}

using AutoClickSelector.Models;
using AutoClickSelector.UI.Controls;
using AutoClickSelector.UI.Themes;
using AutoClickSelector.Services;

namespace AutoClickSelector.UI.Forms;

internal enum CloseChoice
{
    Cancel,
    Exit,
    MinimizeToTray
}

public sealed partial class MainForm
{
    private CloseChoice ShowCloseChoiceDialog()
    {
        CloseChoice choice = CloseChoice.Cancel;

        using var dialog = new Form
        {
            Text = Localization.T("Thoát ứng dụng"),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(360, 164),
            BackColor = UiTheme.Surface,
            Font = UiTheme.Body
        };
        dialog.HandleCreated += (_, _) => ApplyTitleBarTheme(dialog.Handle);

        var message = new Label
        {
            Text = Localization.T("Bạn có muốn thoát?"),
            Font = UiTheme.Heading,
            ForeColor = UiTheme.TextPrimary,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(24, 42)
        };

        var btnExit = new ThemedButton
        {
            Text = Localization.T("Thoát"),
            Variant = ButtonVariant.Danger,
            Tag = "Thoát",
            Bounds = new Rectangle(24, 104, 112, 38)
        };
        btnExit.Click += (_, _) =>
        {
            choice = CloseChoice.Exit;
            dialog.Close();
        };

        var btnMinimize = new ThemedButton
        {
            Text = Localization.T("Thu nhỏ xuống khay"),
            Variant = ButtonVariant.Secondary,
            Tag = "Thu nhỏ xuống khay",
            Bounds = new Rectangle(148, 104, 188, 38)
        };
        btnMinimize.Click += (_, _) =>
        {
            choice = CloseChoice.MinimizeToTray;
            dialog.Close();
        };

        dialog.Controls.AddRange(new Control[] { message, btnExit, btnMinimize });
        dialog.ShowDialog(this);
        return choice;
    }
}

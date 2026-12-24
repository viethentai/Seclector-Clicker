using AutoClickSelector.Models;
using AutoClickSelector.Services;
using AutoClickSelector.UI.Controls;
using AutoClickSelector.UI.Themes;

namespace AutoClickSelector.UI.Forms;

public sealed partial class MainForm
{
    private void BtnEditSelector_Click(object? sender, EventArgs e)
    {
        if (cmbSavedSelectors.SelectedItem is not string oldName ||
            !savedSelectors.TryGetValue(oldName, out string? oldSelector))
        {
            return;
        }

        (string Name, string Selector)? edited = ShowEditSelectorDialog(oldName, oldSelector);
        if (edited is not { } result)
            return;

        bool renamed = !string.Equals(result.Name, oldName, StringComparison.OrdinalIgnoreCase);
        if (renamed && savedSelectors.ContainsKey(result.Name))
        {
            Log(ActivityLevel.Warning, Localization.F("Đã có Selector tên \"{0}\".", result.Name));
            return;
        }

        savedSelectors.Remove(oldName);
        savedSelectors[result.Name] = result.Selector;
        SaveSelectors();
        RefreshSavedSelectorList(result.Name);
        txtSelectorName.Text = result.Name;
        txtSelector.Text = result.Selector;
        Log(ActivityLevel.Success, Localization.F("Đã sửa Selector \"{0}\".", result.Name));
    }

    private (string Name, string Selector)? ShowEditSelectorDialog(string name, string selector)
    {
        using var dialog = new Form
        {
            Text = Localization.T("Sửa Selector"),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(420, 230),
            BackColor = UiTheme.Surface,
            Font = UiTheme.Body
        };
        dialog.HandleCreated += (_, _) => ApplyTitleBarTheme(dialog.Handle);

        var lblName = new Label
        {
            Text = Localization.T("Tên Selector"),
            Font = UiTheme.Small,
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            Location = new Point(20, 16)
        };
        var txtName = new RoundedTextBox
        {
            PlaceholderText = Localization.T("Tên gợi nhớ"),
            Text = name,
            Bounds = new Rectangle(20, 38, 380, 32)
        };

        var lblCss = new Label
        {
            Text = Localization.T("CSS Selector"),
            Font = UiTheme.Small,
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            Location = new Point(20, 80)
        };
        var txtCss = new RoundedTextBox
        {
            PlaceholderText = Localization.T("Ví dụ: button[data-e2e='arrow-right']"),
            Text = selector,
            Bounds = new Rectangle(20, 102, 380, 32)
        };

        var btnOk = new ThemedButton
        {
            Text = Localization.T("Lưu"),
            Variant = ButtonVariant.Primary,
            Tag = "Lưu",
            Bounds = new Rectangle(200, 170, 96, 34)
        };
        btnOk.Click += (_, _) => dialog.DialogResult = DialogResult.OK;

        var btnCancel = new ThemedButton
        {
            Text = Localization.T("Hủy"),
            Variant = ButtonVariant.Secondary,
            Tag = "Hủy",
            Bounds = new Rectangle(304, 170, 96, 34)
        };
        btnCancel.Click += (_, _) => dialog.DialogResult = DialogResult.Cancel;

        dialog.Controls.AddRange(new Control[] { lblName, txtName, lblCss, txtCss, btnOk, btnCancel });

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return null;

        string newName = txtName.Text.Trim();
        string newSelector = txtCss.Text.Trim();
        if (string.IsNullOrWhiteSpace(newName) || string.IsNullOrWhiteSpace(newSelector))
        {
            Log(ActivityLevel.Warning, Localization.T("Tên và CSS Selector không được để trống."));
            return null;
        }

        return (newName, newSelector);
    }
}

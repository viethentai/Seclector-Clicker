using AutoClickSelector.Core;
using AutoClickSelector.Models;
using AutoClickSelector.Services;
using AutoClickSelector.UI.Components;
using AutoClickSelector.UI.Controls;
using AutoClickSelector.UI.Themes;

namespace AutoClickSelector.UI.Forms;

public sealed partial class MainForm
{
    private ThemedButton btnSuggestSelector = null!;
    private Label lblSuggestionHint = null!;
    private ThemedComboBox cmbSelectorSuggestions = null!;

    private void BuildSuggestionRow(SectionCard card)
    {
        lblSuggestionHint = CreateHint("Gợi ý Selector ổn định hơn (chọn để dùng)");
        lblSuggestionHint.Visible = false;
        card.AddRow(lblSuggestionHint);

        cmbSelectorSuggestions = CreateCombo();
        cmbSelectorSuggestions.Visible = false;
        cmbSelectorSuggestions.SelectedIndexChanged += (_, _) =>
        {
            if (cmbSelectorSuggestions.SelectedIndex < 0 || cmbSelectorSuggestions.SelectedItem is not string selector)
                return;

            txtSelector.Text = selector;
            lblSelectorValidation.Text = Localization.T("Đã áp dụng Selector gợi ý. Hãy bấm Kiểm tra trước khi lưu hoặc chạy.");
            lblSelectorValidation.ForeColor = UiTheme.TextMuted;
            lblSelectorValidation.Visible = true;
        };
        card.AddRow(cmbSelectorSuggestions);
    }

    private void BtnSuggestSelector_Click(object? sender, EventArgs e) =>
        StartTrackedBrowserOperation(SuggestSelectorAsync);

    private async Task SuggestSelectorAsync()
    {
        string current = txtSelector.Text.Trim();

        if (!browser.IsConnected)
        {
            Log(ActivityLevel.Warning, Localization.T("Hãy kết nối và chọn tab trước khi lấy gợi ý Selector."));
            return;
        }

        if (string.IsNullOrWhiteSpace(current))
        {
            Log(ActivityLevel.Warning, Localization.T("Hãy chọn phần tử hoặc nhập Selector trước khi lấy gợi ý."));
            return;
        }

        List<SelectorCandidate> candidates = await browser.GetSelectorSuggestionsAsync(current);
        List<string> suggestions = SelectorSuggestionRanker.Rank(candidates, current);

        cmbSelectorSuggestions.Items.Clear();
        cmbSelectorSuggestions.Items.AddRange(suggestions.Cast<object>().ToArray());
        cmbSelectorSuggestions.SelectedIndex = -1;

        bool any = suggestions.Count > 0;
        lblSuggestionHint.Visible = any;
        cmbSelectorSuggestions.Visible = any;

        if (any)
            Log(ActivityLevel.Info, Localization.F("Có {0} Selector gợi ý ổn định hơn.", suggestions.Count));
        else
            Log(ActivityLevel.Info, Localization.T("Chưa tìm được Selector ổn định hơn cho phần tử này."));
    }
}

namespace AutoClickSelector.Services;

/// <summary>
/// Chuyển kết quả kiểm tra Selector trên trang thành lý do dễ hiểu cho người dùng.
/// Thuần logic, không phụ thuộc trình duyệt, nên có thể kiểm thử trực tiếp.
/// </summary>
public static class SelectorDiagnosis
{
    public static string Describe(int total, int visible, int disabled, string? selectorError, string? clickError)
    {
        if (!string.IsNullOrWhiteSpace(selectorError))
            return Localization.F("Selector không hợp lệ: {0}", Shorten(selectorError));

        if (total == 0)
            return Localization.T("Không có phần tử nào khớp Selector trên trang hiện tại. Trang có thể đã đổi, hãy chọn lại phần tử.");

        if (visible == 0)
            return Localization.F(
                "Có {0} phần tử khớp nhưng đều đang ẩn. Nút có thể chưa hiện, hoặc Selector trỏ nhầm phần tử.",
                total);

        if (disabled >= visible)
            return Localization.T("Nút đang hiển thị nhưng bị vô hiệu hóa (disabled).");

        string reason = Localization.T(
            "Nút đang hiển thị nhưng không bấm được, có thể bị lớp phủ che hoặc nằm ngoài khung nhìn.");

        return string.IsNullOrWhiteSpace(clickError)
            ? reason
            : $"{reason} {Localization.F("Lỗi khi bấm: {0}", Shorten(clickError))}";
    }

    private static string Shorten(string text)
    {
        string firstLine = text.Split('\n', 2)[0].Trim();
        return firstLine.Length <= 200 ? firstLine : firstLine[..200] + "…";
    }
}

using AutoClickSelector.Models;

namespace AutoClickSelector.Services;

/// <summary>
/// Lọc và xếp hạng Selector gợi ý. Chỉ giữ Selector khớp đúng một phần tử,
/// vì Selector khớp nhiều phần tử sẽ bấm nhầm khi trang thay đổi.
/// </summary>
public static class SelectorSuggestionRanker
{
    public const int MaxSuggestions = 6;

    public static List<string> Rank(IEnumerable<SelectorCandidate> candidates, string currentSelector)
    {
        return candidates
            .Where(c => !string.IsNullOrWhiteSpace(c.Selector))
            .Where(c => c.Matches == 1)
            .Where(c => !string.Equals(c.Selector, currentSelector?.Trim(), StringComparison.Ordinal))
            .GroupBy(c => c.Selector, StringComparer.Ordinal)
            .Select(group => group.OrderBy(c => c.Priority).First())
            .OrderBy(c => c.Priority)
            .ThenBy(c => c.Selector.Length)
            .Select(c => c.Selector)
            .Take(MaxSuggestions)
            .ToList();
    }
}

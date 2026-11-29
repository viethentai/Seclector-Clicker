namespace AutoClickSelector.Models;

/// <summary>Một Selector gợi ý, cùng số phần tử nó khớp trên trang và độ ưu tiên (số nhỏ hơn là tốt hơn).</summary>
public sealed class SelectorCandidate
{
    public string Selector { get; set; } = string.Empty;

    public int Matches { get; set; }

    public int Priority { get; set; }
}

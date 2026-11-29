namespace AutoClickSelector.Core;

/// <summary>Bấm Selector thất bại; Message là lý do đã được diễn giải cho người dùng.</summary>
public sealed class SelectorClickException(string reason) : Exception(reason)
{
}

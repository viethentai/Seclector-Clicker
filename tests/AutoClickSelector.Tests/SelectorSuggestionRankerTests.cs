using AutoClickSelector.Models;
using AutoClickSelector.Services;
using Xunit;

namespace AutoClickSelector.Tests;

public sealed class SelectorSuggestionRankerTests
{
    private static SelectorCandidate C(string selector, int matches, int priority) =>
        new() { Selector = selector, Matches = matches, Priority = priority };

    [Fact]
    public void Rank_KeepsOnlyUniqueMatches()
    {
        var result = SelectorSuggestionRanker.Rank(new[]
        {
            C("#next", 1, 0),
            C("button.btn", 4, 4),
        }, current: "x");

        Assert.Equal(new[] { "#next" }, result);
    }

    [Fact]
    public void Rank_OrdersByPriorityThenLength()
    {
        var result = SelectorSuggestionRanker.Rank(new[]
        {
            C("button.some-long-class", 1, 4),
            C("button[aria-label=\"Next\"]", 1, 2),
            C("button[data-id=\"x\"]", 1, 1),
            C("#a", 1, 0),
        }, current: "other");

        Assert.Equal(new[] { "#a", "button[data-id=\"x\"]", "button[aria-label=\"Next\"]", "button.some-long-class" }, result);
    }

    [Fact]
    public void Rank_ExcludesCurrentSelector()
    {
        var result = SelectorSuggestionRanker.Rank(new[]
        {
            C("#next", 1, 0),
            C("#other", 1, 0),
        }, current: "  #next  ");

        Assert.Equal(new[] { "#other" }, result);
    }

    [Fact]
    public void Rank_RemovesDuplicatesKeepingBestPriority()
    {
        var result = SelectorSuggestionRanker.Rank(new[]
        {
            C("#same", 1, 3),
            C("#same", 1, 0),
        }, current: "x");

        Assert.Single(result);
        Assert.Equal("#same", result[0]);
    }

    [Fact]
    public void Rank_IgnoresEmptyAndInvalidMatchCounts()
    {
        var result = SelectorSuggestionRanker.Rank(new[]
        {
            C("", 1, 0),
            C("#bad", -1, 0),
            C("#zero", 0, 0),
        }, current: "x");

        Assert.Empty(result);
    }

    [Fact]
    public void Rank_LimitsNumberOfSuggestions()
    {
        var many = Enumerable.Range(0, 20)
            .Select(i => C($"#id{i}", 1, i % 5))
            .ToArray();

        var result = SelectorSuggestionRanker.Rank(many, current: "x");

        Assert.Equal(SelectorSuggestionRanker.MaxSuggestions, result.Count);
    }
}

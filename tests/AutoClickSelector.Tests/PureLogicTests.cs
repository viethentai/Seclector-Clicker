using AutoClickSelector.Models;
using AutoClickSelector.Services;
using Xunit;

namespace AutoClickSelector.Tests;

public sealed class SelectorDiagnosisTests
{
    [Fact]
    public void Describe_NoMatches_SaysElementNotFound()
    {
        string reason = SelectorDiagnosis.Describe(0, 0, 0, null, null);

        Assert.Contains("Không có phần tử nào khớp", reason);
    }

    [Fact]
    public void Describe_MatchesButAllHidden_SaysHidden()
    {
        string reason = SelectorDiagnosis.Describe(2, 0, 0, null, null);

        Assert.Contains("đều đang ẩn", reason);
        Assert.Contains("2", reason);
    }

    [Fact]
    public void Describe_AllVisibleButDisabled_SaysDisabled()
    {
        string reason = SelectorDiagnosis.Describe(2, 2, 2, null, null);

        Assert.Contains("vô hiệu hóa", reason);
    }

    [Fact]
    public void Describe_VisibleButClickFails_SaysCoveredAndIncludesFirstLineOfError()
    {
        string reason = SelectorDiagnosis.Describe(
            3, 3, 0, null,
            "Timeout 1500ms exceeded.\nCall log:\n  - waiting for element");

        Assert.Contains("lớp phủ", reason);
        Assert.Contains("Timeout 1500ms exceeded.", reason);
        Assert.DoesNotContain("Call log", reason);
    }

    [Fact]
    public void Describe_InvalidSelector_ReportsSelectorError()
    {
        string reason = SelectorDiagnosis.Describe(0, 0, 0, "Unexpected token '>'", null);

        Assert.Contains("không hợp lệ", reason);
        Assert.Contains("Unexpected token", reason);
    }

    [Fact]
    public void Describe_LongError_IsShortened()
    {
        string longError = new string('x', 500);

        string reason = SelectorDiagnosis.Describe(1, 1, 0, null, longError);

        Assert.True(reason.Length < 400);
    }
}

public sealed class TextFormatterVideoTimeTests
{
    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(75, "01:15")]
    [InlineData(3725, "1:02:05")]
    [InlineData(-5, "00:00")]
    [InlineData(double.NaN, "00:00")]
    [InlineData(double.PositiveInfinity, "00:00")]
    public void FormatVideoTime_FormatsMinutesAndHours(double seconds, string expected)
    {
        Assert.Equal(expected, TextFormatter.FormatVideoTime(seconds));
    }
}

public sealed class VideoPlaybackStateTests
{
    [Theory]
    [InlineData(120, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(double.NaN, false)]
    [InlineData(double.PositiveInfinity, false)]
    public void HasDuration_OnlyTrueForFinitePositiveDuration(double duration, bool expected)
    {
        var state = new VideoPlaybackState { Duration = duration };

        Assert.Equal(expected, state.HasDuration);
    }
}

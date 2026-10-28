using FluentAssertions;
using School.Tenancy.Application.Common;
using Xunit;

namespace School.Tenancy.Tests;

public class CsvFormulaSanitizerTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"http://evil.com\")", "'=HYPERLINK(\"http://evil.com\")")]
    [InlineData("+cmd|'/c calc'!A0", "'+cmd|'/c calc'!A0")]
    [InlineData("-2+3+cmd|'/c calc'!A0", "'-2+3+cmd|'/c calc'!A0")]
    [InlineData("@SUM(A1:A10)", "'@SUM(A1:A10)")]
    [InlineData("\tmalicious", "'\tmalicious")]
    public void Neutralize_WhenFormulaPresent_ShouldPrependApostrophe(string input, string expected)
    {
        var result = CsvSanitizer.Neutralize(input);
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("Aarav", "Aarav")]
    [InlineData("Delhi Public School", "Delhi Public School")]
    [InlineData("ADM-2026-001", "ADM-2026-001")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Neutralize_WhenNormalText_ShouldRemainUnchanged(string? input, string expected)
    {
        var result = CsvSanitizer.Neutralize(input);
        result.Should().Be(expected);
    }

    [Fact]
    public void StripLeadingApostrophe_WhenPrepended_ShouldRestoreOriginal()
    {
        var original = "=HYPERLINK(\"test\")";
        var neutralized = CsvSanitizer.Neutralize(original);
        var restored = CsvSanitizer.StripLeadingApostrophe(neutralized);

        neutralized.Should().StartWith("'=");
        restored.Should().Be(original);
    }
}

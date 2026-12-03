using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace BugTrack.Tests;

public class ContrastTests
{
    private static string CssPath =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "wwwroot", "css", "site.css"));

    private static string ReadCss() =>
        File.ReadAllText(CssPath);

    private static string GetToken(string css, string name)
    {
        var match = Regex.Match(css, $"--{Regex.Escape(name)}\\s*:\\s*([^;]+);");
        return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
    }

    private static (double r, double g, double b) ParseHex(string hex)
    {
        var h = hex.TrimStart('#');
        if (h.Length == 3) h = string.Concat(h.Select(c => $"{c}{c}"));
        return (
            int.Parse(h.Substring(0, 2), System.Globalization.NumberStyles.HexNumber) / 255.0,
            int.Parse(h.Substring(2, 2), System.Globalization.NumberStyles.HexNumber) / 255.0,
            int.Parse(h.Substring(4, 2), System.Globalization.NumberStyles.HexNumber) / 255.0
        );
    }

    private static double RelativeLuminance(double r, double g, double b)
    {
        double Linear(double c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return 0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);
    }

    private static double ContrastRatio(string hex1, string hex2)
    {
        var (r1, g1, b1) = ParseHex(hex1);
        var (r2, g2, b2) = ParseHex(hex2);
        var l1 = RelativeLuminance(r1, g1, b1);
        var l2 = RelativeLuminance(r2, g2, b2);
        var light = Math.Max(l1, l2);
        var dark = Math.Min(l1, l2);
        return (light + 0.05) / (dark + 0.05);
    }

    [Fact]
    public void Ink_on_chamber0_PassesWCAG_4_5_1()
    {
        var css = ReadCss();
        var ratio = ContrastRatio(GetToken(css, "ink"), GetToken(css, "chamber-0"));
        Assert.True(ratio >= 4.5, $"ink on chamber-0: {ratio:F2}:1 (need 4.5:1)");
    }

    [Fact]
    public void InkDim_on_chamber0_PassesWCAG_4_5_1()
    {
        var css = ReadCss();
        var ratio = ContrastRatio(GetToken(css, "ink-dim"), GetToken(css, "chamber-0"));
        Assert.True(ratio >= 4.5, $"ink-dim on chamber-0: {ratio:F2}:1 (need 4.5:1)");
    }

    [Fact]
    public void InkMute_on_chamber0_PassesWCAG_4_5_1()
    {
        var css = ReadCss();
        var ratio = ContrastRatio(GetToken(css, "ink-mute"), GetToken(css, "chamber-0"));
        Assert.True(ratio >= 4.5, $"ink-mute on chamber-0: {ratio:F2}:1 (need 4.5:1)");
    }

    [Fact]
    public void InkMute_on_chamber2_PassesWCAG_4_5_1()
    {
        var css = ReadCss();
        var ratio = ContrastRatio(GetToken(css, "ink-mute"), GetToken(css, "chamber-2"));
        Assert.True(ratio >= 4.5, $"ink-mute on chamber-2: {ratio:F2}:1 (need 4.5:1)");
    }

    [Fact]
    public void InkOnDark_on_accent_PassesWCAG_4_5_1()
    {
        var css = ReadCss();
        var ratio = ContrastRatio(GetToken(css, "ink-on-dark"), GetToken(css, "accent"));
        Assert.True(ratio >= 4.5, $"ink-on-dark on accent: {ratio:F2}:1 (need 4.5:1)");
    }

    [Fact]
    public void GlassLine_on_chamber1_PassesWCAG_3_1()
    {
        var css = ReadCss();
        var glassLine = GetToken(css, "glass-line");
        // Parse alpha from rgba(0, 0, 0, 0.40)
        var alphaMatch = Regex.Match(glassLine, @"rgba\(\s*0\s*,\s*0\s*,\s*0\s*,\s*([0-9.]+)\s*\)");
        var alpha = alphaMatch.Success ? double.Parse(alphaMatch.Groups[1].Value, CultureInfo.InvariantCulture) : 0.0;
        var bg = ParseHex(GetToken(css, "chamber-1"));
        var fgR = 0.0 * alpha + bg.r * (1 - alpha);
        var fgG = 0.0 * alpha + bg.g * (1 - alpha);
        var fgB = 0.0 * alpha + bg.b * (1 - alpha);
        var fgLum = RelativeLuminance(fgR, fgG, fgB);
        var bgLum = RelativeLuminance(bg.r, bg.g, bg.b);
        var light = Math.Max(fgLum, bgLum);
        var dark = Math.Min(fgLum, bgLum);
        var ratio = (light + 0.05) / (dark + 0.05);
        Assert.True(ratio >= 3.0, $"glass-line on chamber-1: {ratio:F2}:1 (need 3:1)");
    }

    [Fact]
    public void AllDefinedTokens_HexValues()
    {
        var css = ReadCss();
        var tokens = new[] { "ink", "ink-dim", "ink-mute", "ink-on-dark", "accent", "info", "secondary", "success", "warning", "danger", "chamber-0", "chamber-1", "chamber-2" };
        foreach (var token in tokens)
        {
            var value = GetToken(css, token);
            Assert.False(string.IsNullOrEmpty(value), $"Token --{token} not found or empty in site.css");
            var isValidHex = Regex.IsMatch(value, @"^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$");
            Assert.True(isValidHex, $"Token --{token} value '{value}' is not a valid hex color");
        }
    }
}

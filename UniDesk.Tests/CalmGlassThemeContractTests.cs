using System.Collections;
using System.Text.RegularExpressions;
using System.Resources;
using UniDesk.Helpers;

namespace UniDesk.Tests;

public class CalmGlassThemeContractTests
{
    private static readonly string ProjectRoot = FindProjectRoot();

    private static readonly string[] SemanticBrushKeys =
    [
        "WindowSurfaceBrush",
        "SettingsSurfaceBrush",
        "SecondarySurfaceBrush",
        "CardSurfaceBrush",
        "CardHoverBrush",
        "ControlSurfaceBrush",
        "PrimaryTextBrush",
        "SecondaryTextBrush",
        "MutedTextBrush",
        "AccentBrush",
        "AccentForegroundBrush",
        "AccentSoftBrush",
        "FocusRingBrush",
        "DividerBrush",
        "SuccessBrush",
        "WarningBrush",
        "DangerBrush",
        "DangerForegroundBrush"
    ];

    [Fact]
    public void App_ShouldResolveCalmGlassTypographyAndThemeDictionaries()
    {
        var app = ReadProjectFile("UniDesk", "App.xaml");

        Assert.Contains("Resources/Themes/Shared.xaml", app, StringComparison.Ordinal);
        Assert.Contains("Resources/Themes/Dark.xaml", app, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"DisplayFontFamily\"", app, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"ModuleTitleFontFamily\"", app, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"BodyFontFamily\"", app, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"DataFontFamily\"", app, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"CaptionFontFamily\"", app, StringComparison.Ordinal);
        Assert.Contains("#Inter", app, StringComparison.Ordinal);
        Assert.DoesNotContain("#Source Han Sans SC", app, StringComparison.Ordinal);
        Assert.Contains("JetBrains Mono", app, StringComparison.Ordinal);
        Assert.Contains("Microsoft YaHei UI", app, StringComparison.Ordinal);
        Assert.DoesNotContain("Space Grotesk", app, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Light.xaml")]
    [InlineData("Dark.xaml")]
    public void ThemeDictionaries_ShouldKeepWhiteTypographyAndTransparentGlassSurfaces(string fileName)
    {
        var theme = ReadProjectFile("UniDesk", "Resources", "Themes", fileName);

        Assert.Contains("<Color x:Key=\"PrimaryTextColor\">#FFFFFFFF</Color>", theme, StringComparison.Ordinal);
        Assert.Contains("<Color x:Key=\"SecondaryTextColor\">#F0FFFFFF</Color>", theme, StringComparison.Ordinal);
        Assert.Contains("<Color x:Key=\"MutedTextColor\">#BFFFFFFF</Color>", theme, StringComparison.Ordinal);
        Assert.DoesNotContain("<Color x:Key=\"SettingsSurfaceColor\">#FA", theme, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<Color x:Key=\"WindowSurfaceColor\">#FF", theme, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<Color x:Key=\"CardSurfaceColor\">#FF", theme, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Light.xaml")]
    [InlineData("Dark.xaml")]
    public void ThemeDictionaries_ShouldDefineEverySemanticBrush(string fileName)
    {
        var theme = ReadProjectFile("UniDesk", "Resources", "Themes", fileName);

        foreach (var key in SemanticBrushKeys)
        {
            Assert.Contains($"x:Key=\"{key}\"", theme, StringComparison.Ordinal);
        }

        Assert.Contains("x:Key=\"PrimaryBackgroundBrush\"", theme, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"SecondaryBackgroundBrush\"", theme, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"ModuleBackgroundBrush\"", theme, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"GlassHighlightBrush\"", theme, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"AccentForegroundBrush\"", theme, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"DangerForegroundBrush\"", theme, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Light.xaml", "#FF27272A", "#FFFFFFFF")]
    [InlineData("Dark.xaml", "#FF27272A", "#FF1E1E2E")]
    public void ThemeDictionaries_ShouldUseContrastingAccentAndDangerForegrounds(
        string fileName,
        string accentForeground,
        string dangerForeground)
    {
        var theme = ReadProjectFile("UniDesk", "Resources", "Themes", fileName);

        Assert.Contains(
            $"<Color x:Key=\"AccentForegroundColor\">{accentForeground}</Color>",
            theme,
            StringComparison.Ordinal);
        Assert.Contains(
            $"<Color x:Key=\"DangerForegroundColor\">{dangerForeground}</Color>",
            theme,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Fonts_ShouldBeEmbeddedWithOflNotices()
    {
        var project = ReadProjectFile("UniDesk", "UniDesk.csproj");
        var fontDirectory = Path.Combine(ProjectRoot, "UniDesk", "Resources", "Fonts");

        Assert.Contains("<Resource Include=\"Resources\\Fonts\\Inter-*.otf\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("<Resource Include=\"Resources\\Fonts\\SourceHanSansSC-*.otf\"", project, StringComparison.Ordinal);
        Assert.Contains("<Resource Include=\"Resources\\Fonts\\JetBrainsMono-*.ttf\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("<Resource Include=\"Resources\\Fonts\\*.ttf\"", project, StringComparison.Ordinal);

        var fonts = Directory.GetFiles(fontDirectory)
            .Where(path => path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.NotEmpty(fonts);
        Assert.Contains(fonts, path => Path.GetFileName(path).Contains("Inter-Regular", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fonts, path => Path.GetFileName(path).Contains("Inter-Medium", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fonts, path => Path.GetFileName(path).Contains("Inter-SemiBold", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fonts, path => Path.GetFileName(path).Contains("SourceHanSansSC-", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fonts, path => Path.GetFileName(path).Contains("JetBrainsMono", StringComparison.OrdinalIgnoreCase));

        using var resourceStream = typeof(App).Assembly.GetManifestResourceStream("UniDesk.g.resources");
        Assert.NotNull(resourceStream);
        using var resourceReader = new ResourceReader(resourceStream!);
        var embeddedNames = resourceReader.Cast<DictionaryEntry>()
            .Select(entry => entry.Key.ToString())
            .Where(name => name != null)
            .ToArray();
        Assert.Contains(embeddedNames, name => name!.Contains("resources/fonts/inter-regular.otf", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(embeddedNames, name => name!.Contains("resources/fonts/inter-medium.otf", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(embeddedNames, name => name!.Contains("resources/fonts/inter-semibold.otf", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(embeddedNames, name => name!.Contains("resources/fonts/sourcehansanssc-", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("resources/fonts/jetbrainsmono-regular.ttf", embeddedNames, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(embeddedNames, name => name!.Contains("spacegrotesk", StringComparison.OrdinalIgnoreCase));

        var notices = Directory.GetFiles(
            Path.Combine(ProjectRoot, "installer-assets", "licenses"),
            "*OFL*.txt");
        Assert.NotEmpty(notices);
        foreach (var notice in notices)
        {
            var contents = File.ReadAllText(notice);
            Assert.Contains("SIL Open Font License", contents, StringComparison.Ordinal);
            Assert.Contains("Version 1.1", contents, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void SharedTypography_ShouldProvideReadableTextTokens()
    {
        var shared = ReadProjectFile("UniDesk", "Resources", "Themes", "Shared.xaml");

        var fontScaleConverterIndex = shared.IndexOf(
            "<helpers:ScaledFontSizeConverter x:Key=\"ScaledFontSizeConverter\"/>",
            StringComparison.Ordinal);
        var moduleHeaderStyleIndex = shared.IndexOf(
            "<Style x:Key=\"ModuleHeaderTextStyle\"",
            StringComparison.Ordinal);
        Assert.True(fontScaleConverterIndex >= 0);
        Assert.True(fontScaleConverterIndex < moduleHeaderStyleIndex);

        foreach (var key in new[]
                 {
                     "DisplayTextStyle",
                     "BodyTextStyle",
                     "DataTextStyle",
                     "CaptionTextStyle"
                 })
        {
            Assert.Contains($"x:Key=\"{key}\"", shared, StringComparison.Ordinal);
        }

        var implicitTextBlockStyle = ExtractImplicitTextBlockStyle(shared);
        Assert.Contains("BodyFontFamily", implicitTextBlockStyle, StringComparison.Ordinal);
        Assert.Contains("TextOptions.TextRenderingMode", implicitTextBlockStyle, StringComparison.Ordinal);
        Assert.Contains("Value=\"Grayscale\"", implicitTextBlockStyle, StringComparison.Ordinal);
        Assert.Contains("PrimaryTextBrush", implicitTextBlockStyle, StringComparison.Ordinal);
        Assert.DoesNotContain("Property=\"FontSize\"", implicitTextBlockStyle, StringComparison.Ordinal);
        Assert.DoesNotContain("Property=\"LineHeight\"", implicitTextBlockStyle, StringComparison.Ordinal);

        var bodyTextStyle = ExtractStyle(shared, "BodyTextStyle");
        Assert.Contains("Property=\"FontSize\" Value=\"13\"", bodyTextStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"LineHeight\" Value=\"20\"", bodyTextStyle, StringComparison.Ordinal);

        var dataTextStyle = ExtractStyle(shared, "DataTextStyle");
        Assert.Contains("Property=\"LineHeight\" Value=\"18\"", dataTextStyle, StringComparison.Ordinal);

        var moduleHeaderStyle = ExtractStyle(shared, "ModuleHeaderTextStyle");
        Assert.Contains("ModuleTitleFontFamily", moduleHeaderStyle, StringComparison.Ordinal);
        Assert.Contains("ConverterParameter=13", moduleHeaderStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"LineHeight\" Value=\"18\"", moduleHeaderStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"LineStackingStrategy\" Value=\"BlockLineHeight\"", moduleHeaderStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"FontWeight\" Value=\"Medium\"", moduleHeaderStyle, StringComparison.Ordinal);

        var moduleHeaderRowStyle = ExtractStyle(shared, "ModuleHeaderRowStyle");
        Assert.Contains("Property=\"MinHeight\" Value=\"18\"", moduleHeaderRowStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"VerticalAlignment\" Value=\"Center\"", moduleHeaderRowStyle, StringComparison.Ordinal);

        var moduleIconStyle = ExtractStyle(shared, "ModuleHeaderIconContainerStyle");
        Assert.Contains("Property=\"Width\" Value=\"18\"", moduleIconStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"Height\" Value=\"18\"", moduleIconStyle, StringComparison.Ordinal);
        Assert.Contains("Property=\"Margin\" Value=\"0,1,6,-1\"", moduleIconStyle, StringComparison.Ordinal);
    }

    [Fact]
    public void SharedInteractiveStyles_ShouldDefineAllVisualStatesWithoutTransforms()
    {
        var shared = ReadProjectFile("UniDesk", "Resources", "Themes", "Shared.xaml");

        var buttonStyle = ExtractStyle(shared, "CalmButtonStyle");
        Assert.Contains("IsMouseOver", buttonStyle, StringComparison.Ordinal);
        Assert.Contains("IsPressed", buttonStyle, StringComparison.Ordinal);
        Assert.Contains("IsKeyboardFocused", buttonStyle, StringComparison.Ordinal);
        Assert.Contains("IsEnabled", buttonStyle, StringComparison.Ordinal);
        Assert.Contains("FocusRingBrush", buttonStyle, StringComparison.Ordinal);

        var textBoxStyle = ExtractStyle(shared, "CalmTextBoxStyle");
        Assert.Contains("IsMouseOver", textBoxStyle, StringComparison.Ordinal);
        Assert.Contains("IsKeyboardFocused", textBoxStyle, StringComparison.Ordinal);
        Assert.Contains("IsEnabled", textBoxStyle, StringComparison.Ordinal);
        Assert.Contains("FocusRingBrush", textBoxStyle, StringComparison.Ordinal);

        Assert.DoesNotContain("DropShadowEffect", shared, StringComparison.Ordinal);
        Assert.DoesNotContain("ScaleTransform", shared, StringComparison.Ordinal);
        Assert.DoesNotContain("RenderTransform", shared, StringComparison.Ordinal);
        Assert.DoesNotContain("#38FFFFFF", shared, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("#0D2744", shared, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ColorSchemeCatalog_ShouldPreserveEightIdsAndUpdateTheCompleteTintedGlassPalette()
    {
        Assert.Equal(
            new[]
            {
                "Taro",
                "KleinBlueLight",
                "DustyRose",
                "MatchaGreen",
                "HollyGreen",
                "LightGrey",
                "DarkGrey",
                "Black"
            },
            AppColorSchemeCatalog.All.Select(scheme => scheme.Id));

        var catalogSource = ReadProjectFile("UniDesk", "Helpers", "AppColorSchemeCatalog.cs");
        foreach (var colorKey in new[]
                 {
                     "WindowSurfaceColor",
                     "SettingsSurfaceColor",
                     "SecondarySurfaceColor",
                     "CardSurfaceColor",
                     "CardHoverColor",
                     "ControlSurfaceColor",
                     "PrimaryBackgroundColor",
                     "SecondaryBackgroundColor",
                     "ModuleBackgroundColor",
                     "AccentColor",
                     "AccentSoftColor",
                     "FocusRingColor",
                     "DividerColor"
                 })
        {
            Assert.Contains($"SetColor(dictionary, \"{colorKey}\"", catalogSource, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void RuntimeThemeSwitch_ShouldReplaceLightAndDarkDictionariesBeforeApplyingAccent()
    {
        var manager = ReadProjectFile("UniDesk", "Helpers", "AppThemeManager.cs");
        var app = ReadProjectFile("UniDesk", "App.xaml.cs");
        var settings = ReadProjectFile("UniDesk", "ViewModels", "SettingsViewModel.cs");
        var main = ReadProjectFile("UniDesk", "ViewModels", "MainWindowViewModel.cs");

        Assert.Contains("Resources/Themes/Light.xaml", manager, StringComparison.Ordinal);
        Assert.Contains("Resources/Themes/Dark.xaml", manager, StringComparison.Ordinal);
        Assert.Contains("AppColorSchemeCatalog.Apply", manager, StringComparison.Ordinal);
        Assert.Contains("AppThemeManager.Apply", app, StringComparison.Ordinal);
        Assert.Contains("AppThemeManager.Apply", settings, StringComparison.Ordinal);
        Assert.Contains("systemThemeService: _systemThemeService", main, StringComparison.Ordinal);
        Assert.DoesNotContain("AppColorSchemeCatalog.Apply", main, StringComparison.Ordinal);
    }

    private static string ExtractStyle(string document, string key)
    {
        System.Xml.Linq.XNamespace wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var style = System.Xml.Linq.XDocument.Parse(document).Root!.Elements(wpf + "Style")
            .SingleOrDefault(element => (string?)element.Attribute(x + "Key") == key);
        Assert.NotNull(style);
        return style.ToString();
    }

    private static string ExtractImplicitTextBlockStyle(string document)
    {
        var match = Regex.Match(
            document,
            "<Style TargetType=\"TextBlock\">[\\s\\S]*?</Style>",
            RegexOptions.CultureInvariant);
        Assert.True(match.Success, "Missing implicit TextBlock style");
        return match.Value;
    }

    private static string ReadProjectFile(params string[] segments) =>
        File.ReadAllText(Path.Combine([ProjectRoot, .. segments]));

    private static string FindProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "UniDesk.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the UniDesk repository root.");
    }
}

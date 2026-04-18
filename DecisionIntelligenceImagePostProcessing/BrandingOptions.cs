using System.Globalization;

namespace DecisionIntelligenceImagePostProcessing;

internal sealed record BrandingOptions(
    string InputDirectory,
    string OutputDirectory,
    string FontPath,
    int BottomOffsetPx,
    float FontScaleRatio,
    float MinFontSizePx,
    float MaxFontSizePx)
{
    public const string BrandingText = "DecisionIntelligenceBook.ai";

    private const int DefaultBottomOffsetPx = 24;
    private const float DefaultFontScaleRatio = 0.038f;
    private const float DefaultMinFontSizePx = 12f;
    private const float DefaultMaxFontSizePx = 180f;

    public static BrandingOptions LoadFromEnvironment()
    {
        var defaultInputDirectory = ResolveDefaultInputDirectory();
        var inputDirectory = Path.GetFullPath(GetPathVariable("DIIPP_INPUT_DIR", defaultInputDirectory));

        if (!Directory.Exists(inputDirectory))
        {
            throw new DirectoryNotFoundException($"Input directory was not found: {inputDirectory}");
        }

        var defaultOutputDirectory = Path.Combine(Path.GetDirectoryName(inputDirectory) ?? inputDirectory, "ProcessedImages");
        var outputDirectory = Path.GetFullPath(GetPathVariable("DIIPP_OUTPUT_DIR", defaultOutputDirectory));

        var fontPath = Environment.GetEnvironmentVariable("DIIPP_FONT_PATH");
        string normalizedFontPath;
        if (string.IsNullOrWhiteSpace(fontPath))
        {
            normalizedFontPath = ResolveDefaultFontPath()
                ?? throw new InvalidOperationException(
                    "DIIPP_FONT_PATH was not provided and no default system font was found. Set DIIPP_FONT_PATH to a .ttf or .otf file.");

            Console.WriteLine($"DIIPP_FONT_PATH not set. Using default font: {normalizedFontPath}");
        }
        else
        {
            normalizedFontPath = ValidateFontPath(fontPath, "DIIPP_FONT_PATH");
        }

        var bottomOffsetPx = ParseInteger("DIIPP_BOTTOM_OFFSET_PX", DefaultBottomOffsetPx, minimum: 0);
        var fontScaleRatio = ParseFloat("DIIPP_FONT_SCALE_RATIO", DefaultFontScaleRatio, minimumExclusive: 0f, maximumInclusive: 1f);

        return new BrandingOptions(
            inputDirectory,
            outputDirectory,
            normalizedFontPath,
            bottomOffsetPx,
            fontScaleRatio,
            DefaultMinFontSizePx,
            DefaultMaxFontSizePx);
    }

    private static string GetPathVariable(string variableName, string defaultValue)
    {
        var value = Environment.GetEnvironmentVariable(variableName);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static int ParseInteger(string variableName, int defaultValue, int minimum)
    {
        var rawValue = Environment.GetEnvironmentVariable(variableName);
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return defaultValue;
        }

        if (!int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidOperationException($"Environment variable {variableName} must be an integer. Current value: '{rawValue}'.");
        }

        if (value < minimum)
        {
            throw new InvalidOperationException($"Environment variable {variableName} must be >= {minimum}. Current value: {value}.");
        }

        return value;
    }

    private static float ParseFloat(string variableName, float defaultValue, float minimumExclusive, float maximumInclusive)
    {
        var rawValue = Environment.GetEnvironmentVariable(variableName);
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return defaultValue;
        }

        if (!float.TryParse(rawValue, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidOperationException($"Environment variable {variableName} must be a float. Current value: '{rawValue}'.");
        }

        if (value <= minimumExclusive || value > maximumInclusive)
        {
            throw new InvalidOperationException(
                $"Environment variable {variableName} must be > {minimumExclusive.ToString(CultureInfo.InvariantCulture)} and <= {maximumInclusive.ToString(CultureInfo.InvariantCulture)}. Current value: {value.ToString(CultureInfo.InvariantCulture)}.");
        }

        return value;
    }

    private static string ResolveDefaultInputDirectory()
    {
        var candidates = new[]
        {
            Path.Combine(Environment.CurrentDirectory, "RawImages"),
            Path.Combine(Environment.CurrentDirectory, "DecisionIntelligenceImagePostProcessing", "RawImages"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "RawImages")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "RawImages")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "DecisionIntelligenceImagePostProcessing", "RawImages")),
        };

        foreach (var candidate in candidates)
        {
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return candidates[1];
    }

    private static string ValidateFontPath(string fontPath, string settingName)
    {
        var normalizedFontPath = Path.GetFullPath(fontPath);
        if (!File.Exists(normalizedFontPath))
        {
            throw new FileNotFoundException($"Configured font file was not found for {settingName}: {normalizedFontPath}");
        }

        var extension = Path.GetExtension(normalizedFontPath);
        if (!extension.Equals(".ttf", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".otf", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Unsupported font file extension '{extension}' for {settingName}. Use .ttf or .otf.");
        }

        return normalizedFontPath;
    }

    private static string? ResolveDefaultFontPath()
    {
        var windowsFontsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        var candidateDirectories = new List<string>();

        if (!string.IsNullOrWhiteSpace(windowsFontsDirectory))
        {
            candidateDirectories.Add(windowsFontsDirectory);
        }

        candidateDirectories.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts"));
        candidateDirectories.Add(@"C:\Windows\Fonts");

        var preferredTimesStyleFontNames = new[]
        {
            // Preferred: Times New Roman family.
            "times.ttf",
            "Times New Roman.ttf",
            "times new roman.ttf",

            // Near-identical substitutes.
            "NimbusRoman-Regular.otf",
            "NimbusRomanNo9-Regular.otf",
            "LiberationSerif-Regular.ttf",
            "texgyretermes-regular.otf",
            "TeXGyreTermes-Regular.otf",
        };

        var generalFallbackFontNames = new[]
        {
            "segoeui.ttf",
            "arial.ttf",
            "calibri.ttf",
            "tahoma.ttf",
            "verdana.ttf",
        };

        var candidateFontNames = preferredTimesStyleFontNames
            .Concat(generalFallbackFontNames)
            .ToArray();

        foreach (var directory in candidateDirectories.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                continue;
            }

            foreach (var fontFileName in candidateFontNames)
            {
                var fullPath = Path.Combine(directory, fontFileName);
                if (File.Exists(fullPath))
                {
                    return fullPath;
                }
            }
        }

        return null;
    }
}

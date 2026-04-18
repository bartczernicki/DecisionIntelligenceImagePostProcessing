using SkiaSharp;

namespace DecisionIntelligenceImagePostProcessing;

internal sealed class ImageProcessor
{
    private static readonly HashSet<string> SupportedRasterExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
    };
    private static readonly SKColor BrandingTextColor = new(36, 36, 36, 191); // Slightly darker off-black at 75% opacity.

    private readonly BrandingOptions _options;

    public ImageProcessor(BrandingOptions options)
    {
        _options = options;
    }

    public ProcessingReport ProcessAll()
    {
        Directory.CreateDirectory(_options.OutputDirectory);

        using var typeface = SKTypeface.FromFile(_options.FontPath);
        if (typeface is null)
        {
            throw new InvalidOperationException($"Unable to load typeface from '{_options.FontPath}'.");
        }

        var report = new ProcessingReport();
        var files = Directory.EnumerateFiles(_options.InputDirectory, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);

        foreach (var inputPath in files)
        {
            ProcessSingleFile(inputPath, typeface, report);
        }

        return report;
    }

    private void ProcessSingleFile(string inputPath, SKTypeface typeface, ProcessingReport report)
    {
        var extension = Path.GetExtension(inputPath);

        if (!SupportedRasterExtensions.Contains(extension))
        {
            report.AddSkipped(inputPath, $"Unsupported extension '{extension}'.");
            return;
        }

        ProcessRasterFile(inputPath, extension, typeface, report);
    }

    private void ProcessRasterFile(string inputPath, string extension, SKTypeface typeface, ProcessingReport report)
    {
        var outputPath = BuildOutputPath(inputPath);

        try
        {
            using var bitmap = SKBitmap.Decode(inputPath);
            if (bitmap is null)
            {
                report.AddFailed(inputPath, "Image decode failed.");
                return;
            }

            using var canvas = new SKCanvas(bitmap);
            DrawBrandingText(canvas, bitmap.Width, bitmap.Height, typeface);

            if (!TryEncodeBitmap(bitmap, extension, outputPath, out var errorMessage))
            {
                report.AddFailed(inputPath, errorMessage);
                return;
            }

            report.AddProcessed(inputPath, outputPath);
        }
        catch (Exception ex)
        {
            report.AddFailed(inputPath, ex.Message);
        }
    }

    private void DrawBrandingText(SKCanvas canvas, int imageWidth, int imageHeight, SKTypeface typeface)
    {
        var calculatedFontSize = imageWidth * _options.FontScaleRatio;
        var fontSize = Math.Clamp(calculatedFontSize, _options.MinFontSizePx, _options.MaxFontSizePx);

        using var font = new SKFont(typeface, fontSize)
        {
            Subpixel = true,
        };

        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = BrandingTextColor,
            IsStroke = false,
        };

        font.MeasureText(BrandingOptions.BrandingText, out var textBounds, paint);

        var x = ((imageWidth - textBounds.Width) / 2f) - textBounds.Left;
        var y = imageHeight - _options.BottomOffsetPx;

        canvas.DrawText(BrandingOptions.BrandingText, x, y, SKTextAlign.Left, font, paint);
    }

    private string BuildOutputPath(string inputPath)
    {
        var relativePath = Path.GetRelativePath(_options.InputDirectory, inputPath);
        var outputPath = Path.Combine(_options.OutputDirectory, relativePath);

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        return outputPath;
    }

    private static bool TryEncodeBitmap(SKBitmap bitmap, string extension, string outputPath, out string errorMessage)
    {
        var normalizedExtension = extension.ToLowerInvariant();
        if (!TryMapEncodedFormat(normalizedExtension, out var format, out var quality))
        {
            errorMessage = $"No encoder configured for extension '{extension}'.";
            return false;
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var encodedData = image.Encode(format, quality);
        if (encodedData is null)
        {
            errorMessage = $"Encoding failed for extension '{extension}'.";
            return false;
        }

        using var outputStream = File.Open(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        encodedData.SaveTo(outputStream);
        errorMessage = string.Empty;
        return true;
    }

    private static bool TryMapEncodedFormat(string extension, out SKEncodedImageFormat format, out int quality)
    {
        switch (extension)
        {
            case ".png":
                format = SKEncodedImageFormat.Png;
                quality = 100;
                return true;
            case ".jpg":
            case ".jpeg":
                format = SKEncodedImageFormat.Jpeg;
                quality = 95;
                return true;
            default:
                format = SKEncodedImageFormat.Png;
                quality = 100;
                return false;
        }
    }
}

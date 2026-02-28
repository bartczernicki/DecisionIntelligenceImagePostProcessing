namespace DecisionIntelligenceImagePostProcessing;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            var options = BrandingOptions.LoadFromEnvironment();
            var imageProcessor = new ImageProcessor(options);
            var report = imageProcessor.ProcessAll();
            report.PrintSummary();

            return report.FailedCount > 0 ? 1 : 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fatal: {ex.Message}");
            return 1;
        }
    }
}

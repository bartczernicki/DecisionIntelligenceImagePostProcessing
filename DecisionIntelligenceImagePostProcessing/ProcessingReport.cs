namespace DecisionIntelligenceImagePostProcessing;

internal sealed class ProcessingReport
{
    private readonly List<string> _failedMessages = [];
    private readonly List<string> _skippedMessages = [];

    public int ProcessedCount { get; private set; }

    public int FailedCount => _failedMessages.Count;

    public int SkippedCount => _skippedMessages.Count;

    public void AddProcessed(string inputPath, string outputPath)
    {
        ProcessedCount++;
        Console.WriteLine($"Processed: {inputPath} -> {outputPath}");
    }

    public void AddSkipped(string inputPath, string reason)
    {
        _skippedMessages.Add($"{inputPath} ({reason})");
        Console.WriteLine($"Skipped: {inputPath} ({reason})");
    }

    public void AddFailed(string inputPath, string reason)
    {
        _failedMessages.Add($"{inputPath} ({reason})");
        Console.WriteLine($"Failed: {inputPath} ({reason})");
    }

    public void PrintSummary()
    {
        Console.WriteLine();
        Console.WriteLine("=== Branding Summary ===");
        Console.WriteLine($"Processed: {ProcessedCount}");
        Console.WriteLine($"Skipped:   {SkippedCount}");
        Console.WriteLine($"Failed:    {FailedCount}");

        if (_skippedMessages.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Skipped Files:");
            foreach (var message in _skippedMessages)
            {
                Console.WriteLine($"- {message}");
            }
        }

        if (_failedMessages.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Failed Files:");
            foreach (var message in _failedMessages)
            {
                Console.WriteLine($"- {message}");
            }
        }
    }
}

using System.Net.Http;
using System.Text.Json;
using QuizSync.AI;

string? root = FindRepoRoot();

if (root is null)
{
    Console.WriteLine("Loi: Khong tim thay thu muc goc QuizSync.");
    return 1;
}

string demoPath = Path.Combine(root, "samples", "questions", "demo.json");
string sourcePath = Path.Combine(root, "samples", "documents", "network.txt");

string? apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

string? resultJson = null;
string source = "";

if (!string.IsNullOrWhiteSpace(apiKey))
{
    try
    {
        string sourceText = await File.ReadAllTextAsync(sourcePath);

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(60)
        };

        var generator = new GeminiQuizGenerator(httpClient, apiKey);

        string aiJson = await generator.GenerateAsync(sourceText);

        if (!QuizValidator.Validate(aiJson, out string error))
            throw new InvalidOperationException(error);

        resultJson = aiJson;
        source = "Gemini";
    }
    catch (Exception ex)
    {
        Console.WriteLine(
            $"Gemini khong kha dung ({ex.GetType().Name}). Chuyen sang demo.json.");
    }
}
else
{
    Console.WriteLine("Khong co GEMINI_API_KEY. Su dung demo.json.");
}

if (resultJson is null)
{
    try
    {
        string demoJson = await File.ReadAllTextAsync(demoPath);

        using JsonDocument document = JsonDocument.Parse(demoJson);

        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("demo.json phai la mang cau hoi.");

        string wrappedJson = JsonSerializer.Serialize(new
        {
            questions = document.RootElement
        });

        if (!QuizValidator.Validate(wrappedJson, out string error))
            throw new InvalidOperationException(error);

        resultJson = wrappedJson;
        source = "demo.json";
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Loi fallback: {ex.Message}");
        return 1;
    }
}

using (JsonDocument finalDocument = JsonDocument.Parse(resultJson))
{
    int count = finalDocument.RootElement
        .GetProperty("questions")
        .GetArrayLength();

    Console.WriteLine($"Nguon: {source}");
    Console.WriteLine($"So cau hoi: {count}");
}

return 0;

static string? FindRepoRoot()
{
    DirectoryInfo? directory = new DirectoryInfo(Directory.GetCurrentDirectory());

    while (directory is not null)
    {
        string demo = Path.Combine(
            directory.FullName, "samples", "questions", "demo.json");

        string source = Path.Combine(
            directory.FullName, "samples", "documents", "network.txt");

        if (File.Exists(demo) && File.Exists(source))
            return directory.FullName;

        directory = directory.Parent;
    }

    return null;
}
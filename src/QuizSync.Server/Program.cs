
using QuizSync.AI;

System.Console.WriteLine("QuizSync Server setup OK.");

string? apiKey =
    Environment.GetEnvironmentVariable("GEMINI_API_KEY");

if (string.IsNullOrWhiteSpace(apiKey))
{
    System.Console.WriteLine(
        "Chua cau hinh GEMINI_API_KEY. Bo qua chuc nang AI.");
    return;
}

try
{
    string sourcePath = "samples/documents/network.txt";

    if (!File.Exists(sourcePath))
        throw new FileNotFoundException("Khong tim thay tai lieu nguon.");

    string sourceText = await File.ReadAllTextAsync(sourcePath);

    using HttpClient httpClient = new();

    GeminiQuizGenerator generator =
        new(httpClient, apiKey);

    string questions =
        await generator.GenerateAsync(sourceText);

    System.Console.WriteLine("AI tao cau hoi thanh cong.");
    System.Console.WriteLine(questions);
}
catch (Exception ex)
{
    System.Console.WriteLine("Loi khi tao cau hoi AI: " + ex.Message);
}

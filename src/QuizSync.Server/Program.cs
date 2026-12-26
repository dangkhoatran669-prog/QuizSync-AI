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

    if (!QuizValidator.Validate(questions, out string error))
    {
        System.Console.WriteLine("AI tra ve du lieu khong hop le: " + error);
        return;
    }

    System.Console.WriteLine("AI tao 5 cau hoi hop le.");
    System.Console.WriteLine(questions);
}
catch (Exception ex)
{
    System.Console.WriteLine("Loi khi tao cau hoi AI: " + ex.Message);
}

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace QuizSync.AI;

public class GeminiQuizGenerator
{
    private readonly HttpClient _httpClient;

    public GeminiQuizGenerator(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateAsync(string sourceText)
    {
        string? apiKey =
            Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(
                "Chua cau hinh GEMINI_API_KEY.");

        string prompt = $"""
        Dựa vào tài liệu sau, hãy tạo đúng 5 câu hỏi trắc nghiệm.
        Mỗi câu có 4 lựa chọn A, B, C, D.
        Mỗi câu chỉ có một đáp án đúng.
        Có lời giải thích ngắn.
        Chỉ trả về JSON hợp lệ, không thêm Markdown.

        Tài liệu:
        {sourceText}
        """;

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                responseMimeType = "application/json"
            }
        };

        string url =
            "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

        using var request = new HttpRequestMessage(
            HttpMethod.Post, url);

        request.Headers.Add("x-goog-api-key", apiKey);

        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient.SendAsync(request);

        string responseText =
            await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(responseText);

        return document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString()!;
    }
}

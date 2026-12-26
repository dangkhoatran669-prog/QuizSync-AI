
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace QuizSync.AI;

public class GeminiQuizGenerator
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public GeminiQuizGenerator(HttpClient httpClient, string apiKey)
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
    }

    public async Task<string> GenerateAsync(string sourceText)
    {
        if (string.IsNullOrWhiteSpace(sourceText))
            throw new ArgumentException("Tai lieu nguon khong duoc rong.");

        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("API key khong hop le.");

        string prompt = $$"""
            Dua vao tai lieu sau, hay tao dung 5 cau hoi trac nghiem.
            Yeu cau:
            - Moi cau co 4 lua chon A, B, C, D.
            - Moi cau chi co mot dap an dung.
            - Co loi giai thich cho tung cau.
            - Noi dung phai dua tren tai lieu nguon.
            - Khong tu bia thong tin.

            Chi tra ve JSON hop le theo cau truc:
            {
              "questions": [
                {
                  "text": "Noi dung cau hoi",
                  "options": {
                    "A": "Lua chon A",
                    "B": "Lua chon B",
                    "C": "Lua chon C",
                    "D": "Lua chon D"
                  },
                  "correct": "A",
                  "explanation": "Giai thich dap an"
                }
              ]
            }

            Tai lieu nguon:
            {{sourceText}}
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

        const string url =
            "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-goog-api-key", _apiKey);

        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient.SendAsync(request);
        string responseText = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Gemini API loi {(int)response.StatusCode}: {responseText}");
        }

        using var document = JsonDocument.Parse(responseText);

        string result = document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString()!;

        if (!QuizValidator.Validate(result, out string error))
            throw new InvalidOperationException(
                "Ket qua AI khong hop le: " + error);

        return result;
    }
}

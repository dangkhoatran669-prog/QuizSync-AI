using System.Text.Json;

namespace QuizSync.AI;

public static class QuizValidator
{
    public static bool Validate(string json, out string error)
    {
        error = "";

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("questions", out JsonElement questions))
            {
                error = "Thieu danh sach questions.";
                return false;
            }

            if (questions.ValueKind != JsonValueKind.Array ||
                questions.GetArrayLength() != 5)
            {
                error = "Phai co dung 5 cau hoi.";
                return false;
            }

            foreach (JsonElement question in questions.EnumerateArray())
            {
                if (!question.TryGetProperty("text", out JsonElement text) ||
                    string.IsNullOrWhiteSpace(text.GetString()))
                {
                    error = "Cau hoi thieu noi dung.";
                    return false;
                }

                if (!question.TryGetProperty("options", out JsonElement options))
                {
                    error = "Thieu cac lua chon.";
                    return false;
                }

                foreach (string key in new[] { "A", "B", "C", "D" })
                {
                    if (!options.TryGetProperty(key, out JsonElement option) ||
                        string.IsNullOrWhiteSpace(option.GetString()))
                    {
                        error = "Moi cau phai co du A, B, C, D.";
                        return false;
                    }
                }

                if (!question.TryGetProperty("correct", out JsonElement correct) ||
                    correct.ValueKind != JsonValueKind.String ||
                    !new[] { "A", "B", "C", "D" }.Contains(correct.GetString()))
                {
                    error = "Dap an dung khong hop le.";
                    return false;
                }

                if (!question.TryGetProperty("explanation", out JsonElement explanation) ||
                    string.IsNullOrWhiteSpace(explanation.GetString()))
                {
                    error = "Thieu loi giai thich.";
                    return false;
                }
            }

            return true;
        }
        catch (JsonException)
        {
            error = "JSON khong hop le.";
            return false;
        }
    }
}

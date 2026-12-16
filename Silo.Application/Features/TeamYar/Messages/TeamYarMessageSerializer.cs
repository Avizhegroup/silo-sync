using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Silo.Application.Features;

/// <summary>
/// Writes the TeamYar messages (camelCase, no null fields, UTF-8 friendly) and the saved response.
/// </summary>
public static class TeamYarMessageSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Serialize(TeamYarMessage message)
        => JsonSerializer.Serialize(message, message.GetType(), Options);

    /// <summary>
    /// The serials inside a saved message (serials or data[].productSerial).
    /// </summary>
    public static List<string> GetSerials(string json)
    {
        var serials = new List<string>();

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("serials", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                serials.AddRange(list.EnumerateArray()
                                     .Where(e => e.ValueKind == JsonValueKind.String)
                                     .Select(e => e.GetString()!));
            }

            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in data.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object
                        && item.TryGetProperty("productSerial", out var serial)
                        && serial.ValueKind == JsonValueKind.String)
                    {
                        serials.Add(serial.GetString()!);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Not a readable message, so it has no serials.
        }

        return serials;
    }

    /// <summary>
    /// The commandUniqueId of the request a message refers to (ConsumptionCancel), or null.
    /// </summary>
    public static string? GetOriginalCommandUniqueId(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.TryGetProperty("originalCommandUniqueId", out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The text saved into the SEC response: the HTTP status code and the body TeamYar answered.
    /// </summary>
    public static string BuildResponse(int statusCode, string? body)
    {
        object? bodyValue = body;

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                bodyValue = document.RootElement.Clone();
            }
            catch (JsonException)
            {
                // Not JSON, keep the text.
            }
        }

        return JsonSerializer.Serialize(new { statusCode, body = bodyValue }, Options);
    }
}

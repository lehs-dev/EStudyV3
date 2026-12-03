using System.Text.Json;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record SessionModeSettingsDto(int IdleTimeoutSeconds, string AttemptSelection);
public sealed record SessionActivityDto(Guid? BlockId, Guid? ExerciseId, int Position, string Type,
    string SchemaVersion, string? EvaluatorVersion, JsonElement Payload, bool Required, int MaxPoints)
{
    // Explicit allowlist: even a malformed authored prompt with arbitrary
    // extra JSON properties cannot serialize a rubric or author feedback.
    public static SessionActivityDto FromActivity(SessionActivity activity) => new(
        activity.BlockId, activity.ExerciseId, activity.Position, activity.Type.ToString(),
        activity.SchemaVersion, activity.EvaluatorVersion, SafePayload(activity), activity.Required, activity.MaxPoints);

    public static SessionActivityDto Legacy(string instruction) => new(null, null, 1, nameof(BlockType.Instruction),
        "instruction/1", null, JsonSerializer.SerializeToElement(new { text = instruction }), false, 0);

    private static JsonElement SafePayload(SessionActivity activity)
    {
        using var document = JsonDocument.Parse(activity.Payload);
        var root = document.RootElement;
        if (activity.Type == BlockType.Instruction && activity.SchemaVersion == "instruction/1")
            return JsonSerializer.SerializeToElement(new { text = ReadString(root, "text") });
        if (activity.Type == BlockType.Exercise)
        {
            var prompt = ReadString(root, "prompt");
            if (activity.SchemaVersion == "mcq/1" && root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("options", out var options) && options.ValueKind == JsonValueKind.Array)
                return JsonSerializer.SerializeToElement(new
                {
                    prompt,
                    options = options.EnumerateArray().Select(o => new { id = ReadString(o, "id"), text = ReadString(o, "text") }).ToArray()
                });
            if (activity.SchemaVersion is "fill-blank/1" or "typing/1")
                return JsonSerializer.SerializeToElement(new { prompt });
        }
        // Unknown schemas need an explicit learner projection; do not pass raw JSON through.
        return JsonSerializer.SerializeToElement(new { });
    }

    private static string? ReadString(JsonElement root, string key) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(key, out var value)
            && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

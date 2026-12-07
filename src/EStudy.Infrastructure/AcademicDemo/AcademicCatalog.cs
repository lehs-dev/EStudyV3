using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicCatalog
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Fixture fixture;
    private readonly Dictionary<(string Id, string Mode), Activity> activities;
    internal readonly Dictionary<string, Word> Words;
    internal readonly Dictionary<string, Word> WordsByTerm;

    public AcademicCatalog()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("EStudy.Infrastructure.AcademicDemo.catalog.json")!;
        fixture = JsonSerializer.Deserialize<Fixture>(stream, Json)!;
        activities = fixture.Activities.ToDictionary(a => (a.Id, a.Mode));
        Words = fixture.Words.ToDictionary(w => w.Id);
        WordsByTerm = fixture.Words.ToDictionary(w => w.En, StringComparer.OrdinalIgnoreCase);
    }

    internal Activity? Find(string id, string mode) => activities.GetValueOrDefault((id, mode));
    public IReadOnlyList<PlanItem> Plan => fixture.Plan.Select(row => new PlanItem(row[0].GetString()!,
        row[1].GetString()!, row[2].GetString()!, row[3].GetInt32())).ToArray();

    public IReadOnlyList<Word> Dictionary(string? query)
    {
        var key = SearchKey(query ?? "");
        if (key.Length == 0) return fixture.Words;
        return fixture.Words.Select(word => new
        {
            Word = word, Rank = SearchKey(word.En) == key ? 0 : word.Forms?.Any(x => SearchKey(x) == key) == true ? 1
                : SearchKey(word.En).StartsWith(key, StringComparison.Ordinal) ? 2
                : SearchKey(word.En).Contains(key, StringComparison.Ordinal) ||
                  SearchKey(word.Vi).Contains(key, StringComparison.Ordinal) ||
                  word.Senses?.Any(x => SearchKey(x.Vi).Contains(key, StringComparison.Ordinal)) == true ||
                  SearchKey(word.Collocation ?? "").Contains(key, StringComparison.Ordinal) ? 3 : 4
        }).Where(x => x.Rank < 4).OrderBy(x => x.Rank).ThenBy(x => x.Word.En)
            .Select(x => x.Word).ToArray();
    }

    internal static string SearchKey(string text) =>
        Regex.Replace(text.Normalize(System.Text.NormalizationForm.FormD), @"\p{Mn}", "")
            .Trim().ToLowerInvariant().Replace('đ', 'd');

    private sealed record Fixture(Activity[] Activities, Word[] Words, JsonElement[][] Plan);
    public sealed record PlanItem(string Type, string Title, string Id, int Minutes)
    {
        public string CompletionKey => StudyKey(Id);
    }

    internal static string StudyKey(string id) => id.StartsWith("tu-vung/", StringComparison.Ordinal)
        ? string.Join('/', id.Split('/').Take(2))
        : id;
    public sealed record Word(string Id, string En, string Vi, string? Ipa, string? IpaUS, string? Type,
        string? Example, string? Trans, string? Topic, string? Level, string? Collocation, string[]? Forms,
        string[]? Synonyms, Sense[]? Senses, bool Oxford3, bool Oxford5);
    public sealed record Sense(string? Id, string Vi, string? Type, string? Example, string? Trans);
    internal sealed record Activity(string Id, string CompletionKey, string Module, string Title, string? Level,
        string Mode, int Version, Item[] Items);
    internal sealed record Item(string Id, string Type, string Prompt, string[]? Options, string? Correct,
        string[]? Accepted, string? Audio, string? Reference, string? Translation, string? Explanation,
        int? Cue, bool Record, string? Word, string? Back, string? Ipa, bool Visible);
}

using EStudy.Application.Retention;

namespace EStudy.Infrastructure.Retention;

// Fail closed until an approved UC-10 catalogue and P-14 rights evidence exist.
// Never fall back to scraping, an external provider, or synthetic production data.
internal sealed class UnavailableDictionaryCatalogue : IDictionaryCatalogue
{
    public Task<IReadOnlyList<DictionarySense>> SearchAsync(string languageCode, string normalizedPrefix, int take, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        throw new DictionaryUnavailableException();
    }

    public Task<DictionarySense?> FindAsync(Guid entryId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        throw new DictionaryUnavailableException();
    }
}

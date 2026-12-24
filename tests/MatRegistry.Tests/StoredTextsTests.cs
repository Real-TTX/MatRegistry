using System.Globalization;
using MatRegistry.Services;

namespace MatRegistry.Tests;

/// <summary>What the database keeps in English is read in the language of the interface; what is not known stays as it was stored.</summary>
public sealed class StoredTextsTests : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.CurrentUICulture;

    public StoredTextsTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");

    public void Dispose() => CultureInfo.CurrentUICulture = _culture;

    [Theory]
    [InlineData("The remote registry cannot be reached: connection refused.", "Die Registry ist nicht erreichbar.")]
    [InlineData("The registry does not know this. (manifest unknown)", "Die Registry kennt dieses Image nicht.")]
    [InlineData("The source has no manifest “4.0”.", "Diesen Tag gibt es in der Quelle nicht.")]
    [InlineData("The registry answered HTTP 502.", "Die Registry hat mit einem Fehler geantwortet (HTTP 502).")]
    [InlineData("HTTP 503 Service Unavailable", "Die Registry hat mit einem Fehler geantwortet (HTTP 503).")]
    public void A_known_failure_is_translated_and_keeps_the_stored_text(string stored, string expected) => Assert.Equal((expected, stored), StoredTexts.Failure(stored));

    [Theory]
    [InlineData("HTTP 200")]
    [InlineData("Something nobody thought of")]
    public void An_unknown_answer_stays_as_it_is(string stored) => Assert.Equal((stored, null), StoredTexts.Failure(stored));

    [Fact]
    public void No_failure_is_no_text() => Assert.Equal((string.Empty, null), StoredTexts.Failure(null));

    [Theory]
    [InlineData("registry", "created", "Angelegt")]
    [InlineData("registry", "changed", "Geändert")]
    [InlineData("registry", "deleted", "Gelöscht")]
    [InlineData("delete", "remote", "In der angebundenen Registry")]
    [InlineData("token", "PullPush", "Pullen und pushen")]
    [InlineData("access", "clara@example.com: Viewer", "clara@example.com: Lesen")]
    [InlineData("gc", "2 manifests, 7 blobs (1.5 MB), 1 uploads, 0 files", "1.5 MB frei, 7 Blobs und 2 Manifeste entfernt")]
    [InlineData("push", "sha256:0123456789ab", "sha256:0123456789ab")]
    [InlineData("access", "clara@example.com: Someone", "clara@example.com: Someone")]
    [InlineData("copy", null, null)]
    public void The_detail_of_an_activity_is_translated(string action, string? stored, string? expected) => Assert.Equal(expected, StoredTexts.ActivityDetail(action, stored));
}

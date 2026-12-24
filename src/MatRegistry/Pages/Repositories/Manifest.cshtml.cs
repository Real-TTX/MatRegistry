using MatRegistry.Data;
using MatRegistry.Localization;
using MatRegistry.Services;
using MatRegistry.Services.Registry;
using Microsoft.AspNetCore.Mvc;

namespace MatRegistry.Pages.Repositories;

/// <summary>
/// A manifest of a repository: its facts and tags, for an image its config (entrypoint, environment, ports, labels, the steps of the build) and layers, for an index the
/// manifest of every platform, what refers to it (signatures, SBOMs), and its JSON. An Editor deletes it with every tag on it.
/// </summary>
public sealed class ManifestModel(AppDbContext db, BlobStore store, UpstreamClient upstream, RegistrySecrets secrets, InstanceService instance, MenuService menus) : AppPageModel
{
    [BindProperty(SupportsGet = true)] public long Id { get; set; }

    [BindProperty(SupportsGet = true)] public string Digest { get; set; } = string.Empty;

    /// <summary>The tag the page was opened from (a manifest may have several); the title and the pull command name it.</summary>
    [BindProperty(SupportsGet = true)] public string? Tag { get; set; }

    /// <summary>The tag to name: the one it was opened from, else the first; null for a manifest without a tag.</summary>
    public string? Named => Tag is not null && Manifest.Tags.Contains(Tag) ? Tag : Manifest.Tags.Count > 0 ? Manifest.Tags[0] : null;

    public RepositoryDetail Repository { get; private set; } = null!;

    public ManifestDetail Manifest { get; private set; } = null!;

    public string Host { get; private set; } = string.Empty;

    /// <summary>Whether there is a registry the person may copy into; without one the page offers no copy.</summary>
    public bool CanCopy { get; private set; }

    public string Zone => Me.TimeZone;

    public async Task<IActionResult> OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        var actor = RegistryActor.ForUser(Me);
        if (await RepositoryService.GetAsync(db, actor, Id, ct) is not { } repository
            || await RepositoryService.ManifestAsync(new RegistryContext(db, store, upstream, secrets), actor, Id, Digest, ct) is not { } manifest)
        {
            return NotFound();
        }

        Repository = repository;
        CanCopy = (await menus.GetAsync()).CanCopy;
        Manifest = manifest;
        Host = InstanceService.RegistryHost((await instance.SettingsAsync()).PublicUrl, Request);
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        if (!await RepositoryService.DeleteManifestAsync(db, RegistryActor.ForUser(Me), Id, Digest, HttpContext.RequestAborted))
        {
            return NotFound();
        }

        Flash(Text.T("Manifest.Deleted", RegistryNames.Short(Digest)));
        return LocalRedirect($"/Repositories/View?id={Id}");
    }
}

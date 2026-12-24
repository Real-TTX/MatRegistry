using MatRegistry.Data;
using MatRegistry.Localization;
using MatRegistry.Services;
using MatRegistry.Services.Registry;
using Microsoft.AspNetCore.Mvc;

namespace MatRegistry.Pages.Copies;

/// <summary>One copy: from where to where, how far it is (the page follows it while it runs), what came out of it. It can be removed from the list once it ended.</summary>
public sealed class ViewModel(AppDbContext db, MenuService menus) : AppPageModel
{
    [BindProperty(SupportsGet = true)] public Guid Token { get; set; }

    public CopyRow Job { get; private set; } = null!;

    public bool Running => Job.Running;

    /// <summary>Where the finished copy is: its repository here, or its page at the bound registry; null while there is none to open.</summary>
    public string? TargetUrl { get; private set; }

    /// <summary>Whether there is a registry the person may copy into; without one the page offers no copy.</summary>
    public bool CanCopy { get; private set; }

    public string Zone => Me.TimeZone;

    public async Task<IActionResult> OnGetAsync()
    {
        if (await CopyService.GetAsync(db, RegistryActor.ForUser(Me), Token, HttpContext.RequestAborted) is not { } job)
        {
            return NotFound();
        }

        Job = job;
        CanCopy = (await menus.GetAsync()).CanCopy;
        if (job.State == CopyState.Done)
        {
            TargetUrl = await CopyService.TargetUrlAsync(db, RegistryActor.ForUser(Me), job.Input, HttpContext.RequestAborted);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        if (!await CopyService.DeleteAsync(db, RegistryActor.ForUser(Me), Token, HttpContext.RequestAborted))
        {
            return NotFound();
        }

        Flash(Text.T("Copies.Deleted"));
        return LocalRedirect("/Copies");
    }
}

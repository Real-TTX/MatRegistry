using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using MatRegistry.Data;
using Microsoft.AspNetCore.Html;

namespace MatRegistry.Services;

/// <summary>Small helpers for the markup of the toolkit: icons, the logo, initials, sizes.</summary>
public static partial class Ui
{
    public const string AppId = "matregistry";
    public const string AppName = "MatRegistry";

    /// <summary>The accent of MatRegistry: a deep teal, the colour of its icon (white text on it 5.5:1; Matthix.Apps docs/ICONS.md).</summary>
    public const string Accent = "#0f766e";

    [GeneratedRegex("^[a-z0-9-]+$")]
    private static partial Regex NameRegex();

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColourRegex();

    /// <summary>An icon from the page's inline sprite (the toolkit's and the app's own).</summary>
    public static IHtmlContent Icon(string name, string? extraClass = null, string? colour = null)
    {
        if (!NameRegex().IsMatch(name))
        {
            throw new ArgumentException($"'{name}' is not an icon name.", nameof(name));
        }

        var cls = string.IsNullOrEmpty(extraClass) ? "mat-icon" : $"mat-icon {extraClass}";
        var data = IsColour(colour) ? $" data-colour=\"{colour}\"" : string.Empty;
        return new HtmlString($"<svg class=\"{cls}\"{data} aria-hidden=\"true\" focusable=\"false\"><use href=\"#mat-i-{name}\"></use></svg>");
    }

    public static bool IsColour(string? value) => value is not null && ColourRegex().IsMatch(value);

    /// <summary>The mark at the head of the sign-in and the pages without a menu: the icon of MatRegistry.</summary>
    public static IHtmlContent Logo(string size = "md")
        => new HtmlString($"<img class=\"md-mark md-mark--{size}\" src=\"/img/logo/matregistry-mark.svg\" alt=\"{AppName}\" width=\"64\" height=\"64\" />");

    /// <summary>The tinted tile before a name: what kind of thing it is. Tones of the toolkit: accent (kept here), info (another registry), ok, warn, error, or none (grey).</summary>
    public static IHtmlContent Tile(string icon, string? tone = null, string? extraClass = null)
        => new HtmlString($"<span class=\"mat-item__tile{(tone is null ? string.Empty : $" mat-item__tile--{tone}")}{(extraClass is null ? string.Empty : $" {extraClass}")}\" aria-hidden=\"true\">{Icon(icon)}</span>");

    /// <summary>The tile of a repository: a box of a registry MatRegistry serves, or what a cache keeps of another one.</summary>
    public static IHtmlContent RepositoryTile(RegistryKind kind, string? extraClass = null) => kind == RegistryKind.Hosted ? Tile("box", "accent", extraClass) : Tile("cache", "info", extraClass);

    /// <summary>The name of a repository with its registry before it, quieter: <c>team/</c>web, without a space between them.</summary>
    public static IHtmlContent RepositoryName(string? registry, string name)
        => new HtmlString((registry is null ? string.Empty : $"<span class=\"md-registry\">{WebUtility.HtmlEncode(registry)}/</span>") + WebUtility.HtmlEncode(name));

    /// <summary>The tile of a registry: served here, or bound.</summary>
    public static IHtmlContent RegistryTile(RegistryKind kind, string? extraClass = null) => kind == RegistryKind.Hosted ? Tile("registry", "accent", extraClass) : Tile("link", "info", extraClass);

    /// <summary>The tile of an entry of the activity: what was done (push, delete, copy, sign-in …).</summary>
    public static IHtmlContent ActivityTile(string action)
        => action.Contains("delete", StringComparison.OrdinalIgnoreCase) || action.Contains("remove", StringComparison.OrdinalIgnoreCase) ? Tile("trash", "error")
            : action.Contains("push", StringComparison.OrdinalIgnoreCase) ? Tile("upload", "accent")
            : action.Contains("copy", StringComparison.OrdinalIgnoreCase) ? Tile("copy", "info")
            : action.Contains("token", StringComparison.OrdinalIgnoreCase) ? Tile("key")
            : action.Contains("user", StringComparison.OrdinalIgnoreCase) || action.Contains("login", StringComparison.OrdinalIgnoreCase) || action.Contains("access", StringComparison.OrdinalIgnoreCase) ? Tile("users")
            : action.Contains("gc", StringComparison.OrdinalIgnoreCase) || action.Contains("clean", StringComparison.OrdinalIgnoreCase) ? Tile("broom")
            : action.Contains("setting", StringComparison.OrdinalIgnoreCase) ? Tile("settings")
            : Tile("registry");

    /// <summary>A moment as "3 h ago"; the exact time is its tooltip. Nothing for a moment there is not (or <paramref name="none"/>).</summary>
    public static IHtmlContent Ago(DateTime? utc, string? zone, string? none = null)
        => utc is { } moment
            ? new HtmlString($"<time class=\"md-ago\" datetime=\"{moment.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\" title=\"{WebUtility.HtmlEncode(Dates.Stamp(moment, zone))}\">{WebUtility.HtmlEncode(Dates.Ago(moment, zone))}</time>")
            : new HtmlString($"<span class=\"md-none\">{WebUtility.HtmlEncode(none ?? "–")}</span>");

    /// <summary>The host of an address for people: <c>docker.io</c> for Docker Hub's API host, else the host with its port.</summary>
    public static string HostOf(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? (uri.Host is "registry-1.docker.io" or "index.docker.io" ? "docker.io" : uri.Authority) : url ?? string.Empty;

    /// <summary>The end of a media type for people: <c>tar+gzip</c> of <c>application/vnd.oci.image.layer.v1.tar+gzip</c>, <c>json</c> of a config.</summary>
    public static string MediaKind(string mediaType)
    {
        var last = mediaType[(mediaType.LastIndexOf('.') + 1)..];
        return last.StartsWith("v1+", StringComparison.Ordinal) ? last[3..] : last.Contains('/', StringComparison.Ordinal) ? last[(last.LastIndexOf('/') + 1)..] : last;
    }

    /// <summary>A number for people, with the separators of the interface language: 1,293 or 1.293.</summary>
    public static string Number(long value) => value.ToString("N0", CultureInfo.CurrentUICulture);

    /// <summary>A part of a whole in per cent, for a meter: something is never 0 (a sliver stays visible), and never more than 100.</summary>
    public static int Percent(long part, long whole) => part <= 0 || whole <= 0 ? 0 : Math.Clamp((int)Math.Round(100.0 * part / whole), 1, 100);

    public static string Initials(string name)
    {
        var letters = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
        return letters.Length == 0 ? "?" : letters;
    }

    /// <summary>A size for people: 812 B, 14.2 KB, 3.1 MB.</summary>
    public static string Bytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        var culture = CultureInfo.CurrentUICulture;
        return unit == 0 ? $"{bytes} B" : value.ToString(value < 10 ? "0.0" : "0", culture) + " " + units[unit];
    }
}

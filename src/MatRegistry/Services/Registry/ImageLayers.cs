using System.Text.RegularExpressions;
using MatRegistry.Data;

namespace MatRegistry.Services.Registry;

/// <summary>A blob of an image for the page: a layer with its number and the step of the build that made it, or the config (number 0).</summary>
public sealed record LayerRow(int Number, string Digest, string MediaType, long Size, bool Present, string? Step)
{
    public bool IsConfig => Number == 0;
}

/// <summary>The layers of an image with the size of the largest one (the bars of the page are drawn against it).</summary>
public sealed record LayerList(IReadOnlyList<LayerRow> Rows, long Largest, long Total);

/// <summary>
/// The layers of an image as a person reads them: the config of an image names every step of its build, and every step that is not marked as empty made the next layer.
/// So a layer gets the command it comes from. The steps are left out when their number does not fit the layers (a squashed or hand-made image).
/// </summary>
public static partial class ImageLayers
{
    [GeneratedRegex(@"^(/bin/sh -c #\(nop\)\s*|RUN /bin/sh -c |/bin/sh -c )")]
    private static partial Regex ShellRegex();

    [GeneratedRegex(@"\s+# buildkit$")]
    private static partial Regex BuildKitRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();

    public static LayerList Of(IEnumerable<ReferenceRow> references, ImageConfig? config)
        => Of(references.Where(r => r.Kind != ReferenceKind.Manifest).Select(r => (r.Kind == ReferenceKind.Config, r.Digest, r.MediaType, r.Size, r.Present)), config);

    /// <summary>The layers of an image of a remote registry (<paramref name="configDigest"/> names the blob that is its config).</summary>
    public static LayerList Of(IEnumerable<Descriptor> children, string? configDigest, ImageConfig? config)
        => Of(children.Select((c, i) => (i == 0 && c.Digest == configDigest, c.Digest, c.MediaType, c.Size, true)), config);

    /// <summary>A step of a build without the noise of the builder: <c>RUN apk add curl</c> instead of <c>/bin/sh -c apk add curl # buildkit</c>.</summary>
    public static string Command(string step)
    {
        var text = SpaceRegex().Replace(BuildKitRegex().Replace(step.Trim(), string.Empty), " ");
        var match = ShellRegex().Match(text);
        return !match.Success ? text : match.Value.Contains("#(nop)", StringComparison.Ordinal) ? text[match.Length..] : "RUN " + text[match.Length..];
    }

    private static LayerList Of(IEnumerable<(bool IsConfig, string Digest, string MediaType, long Size, bool Present)> blobs, ImageConfig? config)
    {
        var all = blobs.ToList();
        var layers = all.Where(b => !b.IsConfig).ToList();
        var steps = config?.History.Where(h => !h.EmptyLayer).Select(h => Command(h.Step)).ToList() ?? [];
        var fits = steps.Count == layers.Count;
        var rows = layers.Select((l, i) => new LayerRow(i + 1, l.Digest, l.MediaType, l.Size, l.Present, fits && steps[i].Length > 0 ? steps[i] : null))
            .Concat(all.Where(b => b.IsConfig).Select(b => new LayerRow(0, b.Digest, b.MediaType, b.Size, b.Present, null))).ToList();
        return new LayerList(rows, rows.Count == 0 ? 0 : rows.Max(r => r.Size), rows.Sum(r => r.Size));
    }
}

namespace MatRegistry.Services;

/// <summary>One manifest in the list of another one (a platform, a signature): what it is, its digest, where it opens (null: it is not here), a note, its size (0: none).</summary>
public sealed record ManifestRowModel(string Icon, string Title, string Digest, string? Url, string? Note = null, long Size = 0);

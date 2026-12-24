using System.Text.RegularExpressions;
using MatRegistry.Localization;

namespace MatRegistry.Services;

/// <summary>
/// What the database keeps in English (why a copy failed, what a registry answered, the details of the activity) in the language of the person who reads it. A text it does
/// not know stays as it is; the pages keep the stored one behind "Details", because it says more (the host, the HTTP status).
/// </summary>
public static partial class StoredTexts
{
    /// <summary>The start of a stored failure and the text for people; the first that fits counts.</summary>
    private static readonly (string Start, string Key)[] Failures =
    [
        ("The remote registry cannot be reached", "Failure.Unreachable"),
        ("The remote registry did not answer in time", "Failure.Timeout"),
        ("The registry did not accept the credentials", "Failure.Credentials"),
        ("The registry does not allow this", "Failure.Forbidden"),
        ("The registry does not know this", "Failure.Unknown"),
        ("The registry limits the requests", "Failure.Limit"),
        ("The registry does not support this", "Failure.Unsupported"),
        ("The source has no manifest", "Failure.NoTag"),
        ("The source does not have the", "Failure.Incomplete"),
        ("The repository ", "Failure.NoRepository"),
        ("A registry of the copy is gone", "Failure.RegistryGone"),
        ("The address of ", "Failure.Address"),
    ];

    [GeneratedRegex(@"^(?:(?:The registry|The token service of the registry) answered )?HTTP (?<status>[45]\d\d)\b")]
    private static partial Regex StatusRegex();

    [GeneratedRegex(@"^(\d+) manifests, (\d+) blobs \((.+)\), \d+ uploads, \d+ files$")]
    private static partial Regex CollectionRegex();

    /// <summary>A stored failure for people, and what is left to say about it (<c>Raw</c>, null when the text is the stored one).</summary>
    public static (string Text, string? Raw) Failure(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return (string.Empty, null);
        }

        foreach (var (start, key) in Failures)
        {
            if (stored.StartsWith(start, StringComparison.Ordinal))
            {
                return (Text.T(key), stored);
            }
        }

        return StatusRegex().Match(stored) is { Success: true } m ? (Text.T("Failure.Status", m.Groups["status"].Value), stored) : (stored, null);
    }

    /// <summary>The detail of an entry of the activity: what was done with the registry, what a token may do, the role of a person, what a collection removed.</summary>
    public static string? ActivityDetail(string action, string? stored)
    {
        if (string.IsNullOrEmpty(stored))
        {
            return null;
        }

        switch (action, stored)
        {
            case ("registry", "created"): return Text.T("Activity.Detail.created");
            case ("registry", "changed"): return Text.T("Activity.Detail.changed");
            case ("registry", "deleted"): return Text.T("Activity.Detail.deleted");
            case ("delete", "remote"): return Text.T("Activity.Detail.remote");
            case ("token", "Pull"): return Text.T("Tokens.Scope.Pull");
            case ("token", "PullPush"): return Text.T("Tokens.Scope.PullPush");
        }

        if (action == "access" && stored.LastIndexOf(": ", StringComparison.Ordinal) is > 0 and var colon && stored[(colon + 2)..] is "None" or "Viewer" or "Editor")
        {
            return stored[..(colon + 2)] + Text.T("Roles." + stored[(colon + 2)..]);
        }

        return action == "gc" ? Collection(stored) : stored;
    }

    /// <summary>What a garbage collection removed, in one short line.</summary>
    public static string? Collection(string? stored)
        => stored is not null && CollectionRegex().Match(stored) is { Success: true } m ? Text.T("System.Gc.Result", m.Groups[3].Value, m.Groups[2].Value, m.Groups[1].Value) : stored;
}

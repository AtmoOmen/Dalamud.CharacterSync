using System.Globalization;

namespace Dalamud.CharacterSyncX.Storage;

internal sealed record CharacterFilePath
(
    string Root,
    ulong  ContentId,
    string FileName,
    string FullPath
)
{
    internal static CharacterFilePath? Parse(string path)
    {
        if (!Path.IsPathFullyQualified(path))
            return null;

        var fullPath  = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (directory == null)
            return null;

        var name = Path.GetFileName(directory);
        if (name.Length != 25                                                                                                ||
            !name.StartsWith("FFXIV_CHR", StringComparison.OrdinalIgnoreCase)                                                ||
            !ulong.TryParse(name.AsSpan(9), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var contentId) ||
            contentId == 0)
            return null;

        var root = Path.GetDirectoryName(directory);
        return root == null ?
                   null :
                   new CharacterFilePath(root, contentId, Path.GetFileName(fullPath).ToUpperInvariant(), fullPath);
    }
}

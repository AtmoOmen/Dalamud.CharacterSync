using System.Collections.Frozen;

namespace Dalamud.CharacterSyncX.Storage;

internal sealed record SyncOptions
(
    bool              IsEnabled,
    ulong             SourceCid,
    FrozenSet<string> Files
);

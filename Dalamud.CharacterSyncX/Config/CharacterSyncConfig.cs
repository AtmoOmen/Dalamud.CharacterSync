using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using Dalamud.CharacterSyncX.Storage;
using Dalamud.Configuration;

namespace Dalamud.CharacterSyncX.Config;

/// <summary>
///     Plugin configuration.
/// </summary>
[SuppressMessage("StyleCop.CSharp.OrderingRules",        "SA1201:Elements should appear in the correct order", Justification = "Personal choice.")]
[SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1401:Fields should be private",                    Justification = "Easier ImGui ref usage.")]
public class CharacterSyncConfig : IPluginConfiguration
{
    /// <inheritdoc />
    public int Version { get; set; } = 1;

    /// <summary>
    ///     Gets or sets a value indicating whether the plugin is enabled.
    /// </summary>
    public bool IsEnabled = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the HOTBAR.DAT file.
    /// </summary>
    public bool SyncHotbars = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the MACRO.DAT file.
    /// </summary>
    public bool SyncMacro = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the KEYBIND.DAT file.
    /// </summary>
    public bool SyncKeybind = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the LOGFLTR.DAT file.
    /// </summary>
    public bool SyncLogfilter = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the COMMON.DAT file.
    /// </summary>
    public bool SyncCharSettings = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the CONTROL0.DAT file.
    /// </summary>
    public bool SyncKeyboardSettings = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the CONTROL1.DAT file.
    /// </summary>
    public bool SyncGamepadSettings = true;

    /// <summary>
    ///     Gets or sets a value indicating whether to sync the GS.DAT file.
    /// </summary>
    public bool SyncCardSets = true;

    public bool SyncAddon = true;

    public bool SyncUiSave = true;

    /// <summary>
    ///     Gets or sets the Character ID, the value after CHR_*.
    /// </summary>
    public ulong Cid;

    /// <summary>
    ///     Gets or sets the "set name".
    /// </summary>
    public string SetName = string.Empty;

    internal bool SetAllSyncItems(bool enabled)
    {
        if (SyncAddon            == enabled &&
            SyncHotbars          == enabled &&
            SyncMacro            == enabled &&
            SyncKeybind          == enabled &&
            SyncLogfilter        == enabled &&
            SyncCharSettings     == enabled &&
            SyncKeyboardSettings == enabled &&
            SyncGamepadSettings  == enabled &&
            SyncCardSets         == enabled &&
            SyncUiSave           == enabled)
            return false;

        SyncAddon            = enabled;
        SyncHotbars          = enabled;
        SyncMacro            = enabled;
        SyncKeybind          = enabled;
        SyncLogfilter        = enabled;
        SyncCharSettings     = enabled;
        SyncKeyboardSettings = enabled;
        SyncGamepadSettings  = enabled;
        SyncCardSets         = enabled;
        SyncUiSave           = enabled;

        return true;
    }

    internal SyncOptions CreateOptions()
    {
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (SyncAddon)
            files.Add("ADDON.DAT");

        if (SyncHotbars)
            files.Add("HOTBAR.DAT");

        if (SyncMacro)
            files.Add("MACRO.DAT");

        if (SyncKeybind)
            files.Add("KEYBIND.DAT");

        if (SyncLogfilter)
            files.Add("LOGFLTR.DAT");

        if (SyncCharSettings)
            files.Add("COMMON.DAT");

        if (SyncKeyboardSettings)
            files.Add("CONTROL0.DAT");

        if (SyncGamepadSettings)
            files.Add("CONTROL1.DAT");

        if (SyncCardSets)
            files.Add("GS.DAT");

        if (SyncUiSave)
            files.Add("UISAVE.DAT");

        return new SyncOptions(IsEnabled, Cid, files.ToFrozenSet(StringComparer.OrdinalIgnoreCase));
    }
}

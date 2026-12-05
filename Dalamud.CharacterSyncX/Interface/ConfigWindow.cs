using Dalamud.Bindings.ImGui;
using Dalamud.CharacterSyncX.Config;
using Dalamud.CharacterSyncX.Storage;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace Dalamud.CharacterSyncX.Interface;

internal sealed class ConfigWindow : Window
{
    private readonly CharacterSyncEngine? engine;
    private readonly string?              initializationError;
    private          string?              saveError;

    internal ConfigWindow(CharacterSyncEngine? engine, string? initializationError)
        : base("Character Sync X", ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.engine              = engine;
        this.initializationError = initializationError;
    }

    public override void Draw()
    {
        var config  = Service.Configuration;
        var changed = false;

        changed |= ImGui.Checkbox("启用自动同步", ref config.IsEnabled);

        DrawNotices();

        DrawHoverTooltip("更改在下次登录角色时生效。");
        
        ImGui.NewLine();

        changed |= DrawMainCharacter(config);
        
        ImGui.NewLine();

        changed |= DrawSyncItems(config);

        if (changed)
            SaveOptions(config);
    }

    private static bool DrawMainCharacter(CharacterSyncConfig config)
    {
        var changed = false;

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("主角色");
        ImGui.SameLine();

        if (config.Cid == 0)
            ImGui.TextColored(ImGuiColors.DalamudGrey, "未设置");
        else
        {
            ImGui.TextColored(ImGuiColors.TankBlue, config.SetName);
            DrawHoverTooltip($"FFXIV_CHR{config.Cid:X16}");
        }

        var player = Service.ObjectTable.LocalPlayer;
        var playerName = player is null ?
                             null :
                             $"{player.Name}@{player.HomeWorld.Value.Name}";

        var isLoggedIn = playerName                    != null &&
                         Service.PlayerState.ContentId != 0;

        var isMainCharacter = isLoggedIn &&
                              config.Cid == Service.PlayerState.ContentId;

        using (ImRaii.Disabled(!isLoggedIn || isMainCharacter))
        {
            if (ImGui.Button
                (
                    isMainCharacter ?
                        "当前为主角色" :
                        "设置当前角色为主角色"
                ))
            {
                config.Cid     = Service.PlayerState.ContentId;
                config.SetName = playerName!;
                changed        = true;
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            if (!isLoggedIn)
                ImGui.SetTooltip("请先登录角色。");
            else if (isMainCharacter)
                ImGui.SetTooltip("当前角色已设为主角色。");
            else
                ImGui.SetTooltip($"{playerName}\n设置后需正常退出一次角色，使客户端完成配置保存。");
        }

        return changed;
    }

    private static bool DrawSyncItems(CharacterSyncConfig config)
    {
        var changed = false;

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("同步项目");
        ImGui.SameLine();

        if (ImGui.SmallButton("全选"))
            changed |= config.SetAllSyncItems(true);

        ImGui.SameLine();

        if (ImGui.SmallButton("全不选"))
            changed |= config.SetAllSyncItems(false);

        using var table = ImRaii.Table("##sync-items", 2, ImGuiTableFlags.SizingFixedFit);
        if (!table)
            return changed;

        changed |= DrawSyncItem("界面布局",  "ADDON.DAT",    ref config.SyncAddon);
        changed |= DrawSyncItem("热键栏",   "HOTBAR.DAT",   ref config.SyncHotbars);
        changed |= DrawSyncItem("角色宏",   "MACRO.DAT",    ref config.SyncMacro);
        changed |= DrawSyncItem("按键设置",  "KEYBIND.DAT",  ref config.SyncKeybind);
        changed |= DrawSyncItem("聊天过滤",  "LOGFLTR.DAT",  ref config.SyncLogfilter);
        changed |= DrawSyncItem("角色设置",  "COMMON.DAT",   ref config.SyncCharSettings);
        changed |= DrawSyncItem("键盘操作",  "CONTROL0.DAT", ref config.SyncKeyboardSettings);
        changed |= DrawSyncItem("手柄操作",  "CONTROL1.DAT", ref config.SyncGamepadSettings);
        changed |= DrawSyncItem("幻卡与萌宠", "GS.DAT",       ref config.SyncCardSets);
        changed |= DrawSyncItem("综合界面",  "UISAVE.DAT",   ref config.SyncUiSave);

        return changed;
    }

    private static bool DrawSyncItem(string label, string fileName, ref bool value)
    {
        ImGui.TableNextColumn();

        var changed = ImGui.Checkbox(label, ref value);
        DrawHoverTooltip(fileName);

        return changed;
    }

    private static void DrawHoverTooltip(string text)
    {
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(text);
    }

    private void DrawNotices()
    {
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 20f);

        if (initializationError != null)
            ImGui.TextColored(ImGuiColors.DalamudRed, $"同步未启动：{initializationError}");

        if (saveError != null)
            ImGui.TextColored(ImGuiColors.DalamudRed, $"设置保存失败：{saveError}");

        if (engine?.LastError is { } syncError)
            ImGui.TextColored(ImGuiColors.DalamudRed, $"同步异常：{syncError}");

        if (engine is { WaitForLogout: true })
            ImGui.TextColored(ImGuiColors.DalamudYellow, "插件在登录后加载，本次会话不会同步。正常退出到角色选择后重新登录即可。");

        ImGui.PopTextWrapPos();

    }

    private void SaveOptions(CharacterSyncConfig config)
    {
        try
        {
            engine?.UpdateOptions(config.CreateOptions());
            Service.Interface.SavePluginConfig(config);
            saveError = null;
        }
        catch (Exception exception)
        {
            saveError = exception.Message;
            Service.Log.Error(exception, "无法保存同步设置");
        }
    }
}

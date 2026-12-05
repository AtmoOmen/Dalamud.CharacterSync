using Dalamud.CharacterSyncX.Config;
using Dalamud.CharacterSyncX.Interface;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.CharacterSyncX.Storage;

namespace Dalamud.CharacterSyncX;

/// <summary>
///     Main plugin class.
/// </summary>
internal sealed class CharacterSyncPlugin : IDalamudPlugin
{
    private readonly WindowSystem         windowSystem;
    private readonly ConfigWindow         configWindow;
    private readonly CharacterSyncEngine? engine;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CharacterSyncPlugin" /> class.
    /// </summary>
    public CharacterSyncPlugin(IDalamudPluginInterface dalamud)
    {
        dalamud.Create<Service>();
        Service.Configuration = Service.Interface.GetPluginConfig() as CharacterSyncConfig ?? new();

        string? initializationError = null;

        try
        {
            engine = new CharacterSyncEngine(Service.Configuration.CreateOptions());
        }
        catch (Exception exception)
        {
            initializationError = exception.Message;
            Service.Log.Error(exception, "无法初始化角色配置同步，游戏文件读取未被修改");
        }

        configWindow = new ConfigWindow(engine, initializationError);
        windowSystem = new("CharacterSync");
        windowSystem.AddWindow(configWindow);

        Service.Interface.UiBuilder.Draw         += windowSystem.Draw;
        Service.Interface.UiBuilder.OpenConfigUi += configWindow.Toggle;

        Service.CommandManager.AddHandler
        (
            "/pcharsync",
            new CommandInfo(OnChatCommand)
            {
                HelpMessage = "打开配置界面；使用 on 或 off 启用或停用自动同步",
                ShowInHelp  = true
            }
        );

    }

    /// <inheritdoc />
    public void Dispose()
    {
        Service.CommandManager.RemoveHandler("/pcharsync");
        Service.Interface.UiBuilder.Draw         -= windowSystem.Draw;
        Service.Interface.UiBuilder.OpenConfigUi -= configWindow.Toggle;
        engine?.Dispose();
        windowSystem.RemoveAllWindows();
    }

    private void OnChatCommand(string command, string arguments)
    {
        switch (arguments.Trim().ToLowerInvariant())
        {
            case "":
                configWindow.Toggle();
                return;
            case "on":
                Service.Configuration.IsEnabled = true;
                break;
            case "off":
                Service.Configuration.IsEnabled = false;
                break;
            default:
                Service.ChatGui.Print($"用法：{command} [on|off]");
                return;
        }

        try
        {
            engine?.UpdateOptions(Service.Configuration.CreateOptions());
            Service.Interface.SavePluginConfig(Service.Configuration);
            Service.ChatGui.Print
            (
                Service.Configuration.IsEnabled ?
                    "自动同步已启用，同步范围在下次登录时应用。" :
                    "自动同步已停用，已加载的设置不会撤销。"
            );
        }
        catch (Exception exception)
        {
            Service.Log.Error(exception, "无法保存同步设置");
            Service.ChatGui.Print($"设置保存失败：{exception.Message}");
        }
    }
}

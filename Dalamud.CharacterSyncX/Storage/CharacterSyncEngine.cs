using System.Runtime.InteropServices;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.System.File;

namespace Dalamud.CharacterSyncX.Storage;

internal sealed unsafe class CharacterSyncEngine : IDisposable
{
    private readonly Lock                   gate = new();
    private readonly Hook<OpenFileDelegate> hook;
    private          SyncOptions            options;
    private          SyncOptions?           sessionOptions;
    private          ulong                  sessionContentId;
    private          bool                   waitForLogout;
    private          bool                   disposed;
    private          string?                lastError;

    internal CharacterSyncEngine(SyncOptions options)
    {
        this.options  = options;
        waitForLogout = Service.ClientState.IsLoggedIn;
        hook = Service.Interop.HookFromAddress<OpenFileDelegate>
        (
            (nint)FileInterface.MemberFunctionPointers.OpenFile,
            OpenFileDetour
        );

        try
        {
            hook.Enable();
        }
        catch
        {
            hook.Dispose();
            throw;
        }

        Service.ClientState.Logout += OnLogout;
    }

    internal string? LastError => Volatile.Read(ref lastError);

    internal bool WaitForLogout => Volatile.Read(ref waitForLogout);

    private delegate byte OpenFileDelegate(FileInterface* fileInterface, char* path, OpenFileMode mode);

    public void Dispose()
    {
        Service.ClientState.Logout -= OnLogout;

        lock (gate)
        {
            disposed = true;
        }

        hook.Dispose();
    }

    internal void UpdateOptions(SyncOptions updated) => Volatile.Write(ref options, updated);

    private void OnLogout(int logoutType, int code)
    {
        lock (gate)
        {
            waitForLogout    = false;
            sessionOptions   = null;
            sessionContentId = 0;
            Volatile.Write(ref lastError, null);
        }
    }

    private byte OpenFileDetour(FileInterface* fileInterface, char* path, OpenFileMode mode)
    {
        string? sourcePath = null;

        if (mode == OpenFileMode.Read)
        {
            try
            {
                var originalPath = Marshal.PtrToStringUni((nint)path);

                if (originalPath != null)
                {
                    lock (gate)
                    {
                        if (!disposed && !waitForLogout)
                            sourcePath = ResolveSourcePath(originalPath);
                    }
                }
            }
            catch (Exception exception)
            {
                sourcePath = null;
                Volatile.Write(ref lastError, exception.Message);
                Service.Log.Error(exception, "角色配置同步失败");
            }
        }

        if (sourcePath == null)
            return hook.Original(fileInterface, path, mode);

        fixed (char* redirectedPath = sourcePath)
        {
            var result = hook.Original(fileInterface, redirectedPath, mode);

            if (result == 1)
            {
                Service.Log.Information("同步角色配置：{Path}", sourcePath);
            }
            else
            {
                Volatile.Write(ref lastError, $"同步配置打开失败，客户端返回 {result}，请检查日志。");
                Service.Log.Error("同步配置打开失败：{Path}，返回 {Result}", sourcePath, result);
            }

            return result;
        }
    }

    private string? ResolveSourcePath(string path)
    {
        var target = CharacterFilePath.Parse(path);
        if (target == null)
            return null;

        if (target.ContentId != sessionContentId)
        {
            sessionContentId = target.ContentId;
            sessionOptions   = Volatile.Read(ref options);
        }

        var selection = sessionOptions!;
        if (!Volatile.Read(ref options).IsEnabled || !selection.IsEnabled || selection.SourceCid == 0 || target.ContentId == selection.SourceCid)
            return null;

        if (!selection.Files.Contains(target.FileName))
            return null;

        var source = Path.Combine(target.Root, $"FFXIV_CHR{selection.SourceCid:X16}", target.FileName);
        if (source.StartsWith(@"\\?\", StringComparison.Ordinal))
            return source;

        return source.StartsWith(@"\\", StringComparison.Ordinal) ?
                   @"\\?\UNC\" + source[2..] :
                   @"\\?\"     + source;
    }
}

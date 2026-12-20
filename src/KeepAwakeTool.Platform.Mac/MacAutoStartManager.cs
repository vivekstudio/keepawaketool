using System;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Platform.Mac.Interop;

namespace KeepAwakeTool.Platform.Mac;

/// <summary>
/// Login-item registration via SMAppService.mainApp, which Objective-C calls
/// <c>+[SMAppService mainAppService]</c> (macOS 13+; baseline here is 14+).
/// SMAppServiceStatus: 0 = NotRegistered, 1 = Enabled, 2 = RequiresApproval, 3 = NotFound.
/// </summary>
public sealed class MacAutoStartManager : IAutoStartManager
{
    private readonly Action<string, string>? _log;
    public MacAutoStartManager(Action<string, string>? log = null) => _log = log;

    private const string ServiceManagement =
        "/System/Library/Frameworks/ServiceManagement.framework/ServiceManagement";

    // objc_getClass only finds classes from frameworks already loaded into the process,
    // and nothing else in the app loads ServiceManagement.
    private static readonly Lazy<bool> _loaded = new(() =>
        System.Runtime.InteropServices.NativeLibrary.TryLoad(ServiceManagement, out _));

    private static IntPtr MainAppService()
    {
        if (!_loaded.Value) return IntPtr.Zero;
        var cls = ObjC.objc_getClass("SMAppService");
        // Swift's "mainApp" is "mainAppService" in Objective-C. Sending "mainApp" crashed v1.0.0.
        return ObjC.RespondsTo(cls, "mainAppService") ? ObjC.Send(cls, "mainAppService") : IntPtr.Zero;
    }

    public bool IsEnabled
    {
        get
        {
            var svc = MainAppService();
            if (!ObjC.RespondsTo(svc, "status")) return false;
            return ObjC.SendLong(svc, "status") == 1; // SMAppServiceStatusEnabled
        }
    }

    public void Enable()
    {
        var svc = MainAppService();
        if (!ObjC.RespondsTo(svc, "registerAndReturnError:")) { _log?.Invoke("ERROR", "SMAppService unavailable"); return; }
        // Fails when the app runs from a translocated or unsigned location, e.g. straight from Downloads.
        if (!ObjC.SendBoolPtr(svc, "registerAndReturnError:", IntPtr.Zero))
            _log?.Invoke("WARN", "Could not add KeepAwake to Login Items (move it to Applications and try again)");
    }

    public void Disable()
    {
        var svc = MainAppService();
        if (!ObjC.RespondsTo(svc, "unregisterAndReturnError:")) { _log?.Invoke("ERROR", "SMAppService unavailable"); return; }
        if (!ObjC.SendBoolPtr(svc, "unregisterAndReturnError:", IntPtr.Zero))
            _log?.Invoke("WARN", "Could not remove KeepAwake from Login Items");
    }
}

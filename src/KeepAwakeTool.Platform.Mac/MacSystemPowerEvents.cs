using System;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Platform.Mac.Interop;

namespace KeepAwakeTool.Platform.Mac;

public sealed class MacSystemPowerEvents : ISystemPowerEvents
{
    public event Action? Resumed;

    private RunLoopThread? _loop;
    private uint _rootPort;
    private uint _notifier;
    private IntPtr _notifyPort;
    private IntPtr _source;
    private IOKit.IOServiceInterestCallback? _callback; // kept alive against GC

    public void Start()
    {
        if (_loop is not null) return;
        _callback = OnPower;
        var cbPtr = System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(_callback);

        _loop = new RunLoopThread("KAT-PowerEvents", () =>
        {
            _rootPort = IOKit.IORegisterForSystemPower(IntPtr.Zero, out _notifyPort, cbPtr, out _notifier);
            if (_notifyPort != IntPtr.Zero)
            {
                _source = IOKit.IONotificationPortGetRunLoopSource(_notifyPort);
                if (_source != IntPtr.Zero)
                    CoreFoundation.CFRunLoopAddSource(
                        CoreFoundation.CFRunLoopGetCurrent(), _source, CoreFoundation.kCFRunLoopCommonModes);
            }
        });
        _loop.Start();
    }

    private void OnPower(IntPtr refcon, IntPtr service, uint messageType, IntPtr messageArgument)
    {
        // Acknowledge sleep/wake messages so the system is not blocked.
        IOKit.IOAllowPowerChange(_rootPort, messageArgument);
        if (messageType == IOKit.kIOMessageSystemHasPoweredOn) Resumed?.Invoke();
    }

    public void Stop()
    {
        if (_loop is null) return;
        // Stop the run loop thread first, so no callback is running while the ports go away,
        // and take the port's source out of the loop before destroying the port.
        var rl = _loop.RunLoop;
        if (rl != IntPtr.Zero && _source != IntPtr.Zero)
            CoreFoundation.CFRunLoopRemoveSource(rl, _source, CoreFoundation.kCFRunLoopCommonModes);
        _source = IntPtr.Zero;
        _loop.Dispose();
        _loop = null;

        // IODeregisterForSystemPower releases the notifier object but neither closes the
        // root-port connection nor destroys the notification port, so both are released here.
        if (_notifier != 0) IOKit.IODeregisterForSystemPower(ref _notifier);
        if (_notifyPort != IntPtr.Zero) { IOKit.IONotificationPortDestroy(_notifyPort); _notifyPort = IntPtr.Zero; }
        if (_rootPort != 0) { IOKit.IOServiceClose(_rootPort); _rootPort = 0; }
        _callback = null;
    }

    public void Dispose() => Stop();
}

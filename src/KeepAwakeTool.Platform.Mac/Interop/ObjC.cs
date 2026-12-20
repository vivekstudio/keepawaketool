using System;
using System.Runtime.InteropServices;

namespace KeepAwakeTool.Platform.Mac.Interop;

internal static class ObjC
{
    private const string Lib = "/usr/lib/libobjc.A.dylib";

    [DllImport(Lib)]
    internal static extern IntPtr objc_getClass([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(Lib)]
    internal static extern IntPtr sel_registerName([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport(Lib)]
    internal static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    internal static extern IntPtr objc_msgSend_ptr(IntPtr receiver, IntPtr selector, IntPtr arg1);

    // long-returning variant for SMAppServiceStatus
    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    internal static extern long objc_msgSend_long(IntPtr receiver, IntPtr selector);

    [DllImport(Lib)]
    internal static extern IntPtr object_getClass(IntPtr obj);

    [DllImport(Lib)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool class_respondsToSelector(IntPtr cls, IntPtr sel);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool objc_msgSend_bool_ptr(IntPtr receiver, IntPtr selector, IntPtr arg1);

    /// <summary>
    /// True when <paramref name="receiver"/> (a class or an instance) answers <paramref name="sel"/>.
    /// An Objective-C exception from an unknown selector cannot be caught in .NET and aborts the
    /// whole process, so check before every send.
    /// </summary>
    internal static bool RespondsTo(IntPtr receiver, string sel) =>
        receiver != IntPtr.Zero && class_respondsToSelector(object_getClass(receiver), sel_registerName(sel));

    internal static bool SendBoolPtr(IntPtr r, string sel, IntPtr a) => objc_msgSend_bool_ptr(r, sel_registerName(sel), a);

    internal static IntPtr Send(IntPtr r, string sel) => objc_msgSend(r, sel_registerName(sel));
    internal static IntPtr SendPtr(IntPtr r, string sel, IntPtr a) => objc_msgSend_ptr(r, sel_registerName(sel), a);
    internal static long SendLong(IntPtr r, string sel) => objc_msgSend_long(r, sel_registerName(sel));
}

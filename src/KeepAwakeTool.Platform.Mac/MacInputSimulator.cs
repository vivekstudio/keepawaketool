using System;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Platform.Mac.Interop;

namespace KeepAwakeTool.Platform.Mac;

/// <summary>
/// Posts synthetic mouse and key events with CGEvent. macOS gives no per-event result, so a
/// nudge counts as sent when the event could be created and posted. Without Accessibility
/// permission the events are dropped silently, which <see cref="MacPermissionGate"/> catches
/// before the engine ever calls this.
/// </summary>
public sealed class MacInputSimulator : IInputSimulator
{
    private int _jiggleSign = 1;

    public bool MoveMouse(MouseMode mode, int jigglePixels)
    {
        // Current cursor position via a throwaway event.
        var probe = CoreGraphics.CGEventCreate(IntPtr.Zero);
        if (probe == IntPtr.Zero) return false;
        var pos = CoreGraphics.CGEventGetLocation(probe);
        CoreFoundation.CFRelease(probe);

        double dx = 0;
        if (mode == MouseMode.Jiggle)
        {
            dx = _jiggleSign * jigglePixels;
            _jiggleSign = -_jiggleSign;
        }

        var target = new CoreGraphics.CGPoint(pos.X + dx, pos.Y);
        var move = CoreGraphics.CGEventCreateMouseEvent(IntPtr.Zero,
            CoreGraphics.kCGEventMouseMoved, target, 0);
        if (move == IntPtr.Zero) return false;
        CoreGraphics.CGEventPost(CoreGraphics.kCGHIDEventTap, move);
        CoreFoundation.CFRelease(move);
        return true;
    }

    public bool SendKey(VirtualKey key)
    {
        ushort code = key switch
        {
            VirtualKey.F13 => 105,
            VirtualKey.F14 => 107,
            VirtualKey.F15 => 113,
            _ => 113
        };
        var ok = true;
        foreach (var down in new[] { true, false })
        {
            var ev = CoreGraphics.CGEventCreateKeyboardEvent(IntPtr.Zero, code, down);
            if (ev == IntPtr.Zero) { ok = false; continue; }
            CoreGraphics.CGEventPost(CoreGraphics.kCGHIDEventTap, ev);
            CoreFoundation.CFRelease(ev);
        }
        return ok;
    }
}

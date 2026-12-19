using System.Collections.Generic;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.Core.Tests.Fakes;

public sealed class FakeInputSimulator : IInputSimulator
{
    public List<(MouseMode mode, int px)> MouseMoves { get; } = new();
    public List<VirtualKey> Keys { get; } = new();

    /// <summary>Set false to simulate the OS refusing input.</summary>
    public bool Accept { get; set; } = true;

    public bool MoveMouse(MouseMode mode, int jigglePixels) { MouseMoves.Add((mode, jigglePixels)); return Accept; }
    public bool SendKey(VirtualKey key) { Keys.Add(key); return Accept; }
}

using KeepAwakeTool.Core.Activity;

namespace KeepAwakeTool.Core.Platform;

public interface IInputSimulator
{
    /// <returns><c>false</c> when the OS refused the input (e.g. it was blocked).</returns>
    bool MoveMouse(MouseMode mode, int jigglePixels);

    /// <returns><c>false</c> when the OS refused the input (e.g. it was blocked).</returns>
    bool SendKey(VirtualKey key);
}

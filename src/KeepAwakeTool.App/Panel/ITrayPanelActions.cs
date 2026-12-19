using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Scheduling;

namespace KeepAwakeTool.App.Panel;

/// <summary>What the tray panel's controls do. Implemented by the tray controller.</summary>
public interface ITrayPanelActions
{
    void SetOn(bool on);
    void SetMode(KeepAwakeMode mode);
    void PickTimer(QuickTimer timer);
    void OpenSettings();
    void Quit();
}

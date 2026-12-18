namespace KeepAwakeTool.Core.Activity;

/// <summary>Why the scheduler is in <see cref="EngineState.Paused"/>.</summary>
public enum PauseReason { None, User, Locked, LowBattery }

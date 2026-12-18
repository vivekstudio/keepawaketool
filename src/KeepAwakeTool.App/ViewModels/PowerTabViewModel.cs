using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;

namespace KeepAwakeTool.App.ViewModels;

/// <summary>The Power page: the three modes as radio cards.</summary>
public sealed class PowerTabViewModel : SettingsSection
{
    private KeepAwakeMode _mode;
    public KeepAwakeMode Mode
    {
        get => _mode;
        set
        {
            if (!Set(ref _mode, value)) return;
            OnPropertyChanged(nameof(IsStayActive));
            OnPropertyChanged(nameof(IsScreenOff));
            OnPropertyChanged(nameof(IsPowerSave));
            OnPropertyChanged(nameof(ForceDisplayOffAfterInjection));
            OnPropertyChanged(nameof(PowerSaveMode));
        }
    }

    public bool IsStayActive { get => Mode == KeepAwakeMode.StayActive; set { if (value) Mode = KeepAwakeMode.StayActive; } }
    public bool IsScreenOff { get => Mode == KeepAwakeMode.ScreenOff; set { if (value) Mode = KeepAwakeMode.ScreenOff; } }
    public bool IsPowerSave { get => Mode == KeepAwakeMode.PowerSave; set { if (value) Mode = KeepAwakeMode.PowerSave; } }

    public bool ForceDisplayOffAfterInjection => Mode == KeepAwakeMode.ScreenOff;
    public bool PowerSaveMode => Mode == KeepAwakeMode.PowerSave;

    public PowerTabViewModel(AppConfig cfg) => Load(cfg);

    protected override void LoadCore(AppConfig cfg) => Mode = KeepAwakeModes.FromConfig(cfg.Power);

    public PowerConfig Build(PowerConfig current) => KeepAwakeModes.Apply(current, Mode);

    public override AppConfig ApplyTo(AppConfig current) => current with { Power = Build(current.Power) };
}

using System;
using KeepAwakeTool.App.ViewModels;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Scheduling;

namespace KeepAwakeTool.App.Panel;

public sealed class TrayPanelViewModel : ObservableObject
{
    private readonly ITrayPanelActions _actions;
    private readonly Func<PanelInputs> _snapshot;
    private PanelView _view = new();

    public TrayPanelViewModel(ITrayPanelActions actions, Func<PanelInputs> snapshot)
    {
        _actions = actions;
        _snapshot = snapshot;
        SelectModeCommand = new RelayCommand(p =>
        {
            if (Enum.TryParse<KeepAwakeMode>(p, out var m)) { _actions.SetMode(m); Refresh(); }
        });
        PickTimerCommand = new RelayCommand(p =>
        {
            if (Enum.TryParse<QuickTimer>(p, out var t)) { _actions.PickTimer(t); Refresh(); }
        });
        OpenSettingsCommand = new RelayCommand(_ => _actions.OpenSettings());
        QuitCommand = new RelayCommand(_ => _actions.Quit());
        Refresh();
    }

    public PanelView View { get => _view; private set => SetField(ref _view, value); }

    /// Bound two-way to the Keep awake switch.
    public bool IsOn
    {
        get => _view.IsOn;
        set
        {
            if (value == _view.IsOn) return;
            _actions.SetOn(value);
            Refresh();
        }
    }

    public RelayCommand SelectModeCommand { get; }
    public RelayCommand PickTimerCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand QuitCommand { get; }

    public void Refresh()
    {
        var wasOn = _view.IsOn;
        View = PanelView.Build(_snapshot());
        if (wasOn != _view.IsOn) OnPropertyChanged(nameof(IsOn));
    }
}

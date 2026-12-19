using System;
using System.Runtime.CompilerServices;
using KeepAwakeTool.Core.Config;

namespace KeepAwakeTool.App.ViewModels;

/// <summary>
/// One page of Settings. Pages save as soon as something changes: a user edit raises
/// <see cref="Edited"/>, and the window writes <see cref="ApplyTo"/> to the config file.
/// </summary>
public abstract class SettingsSection : ObservableObject
{
    private int _loading;

    /// <summary>Raised after a user edit, but not while <see cref="Load"/> is filling the page.</summary>
    public event Action? Edited;

    /// <summary>Fills the page from a config without raising <see cref="Edited"/>.</summary>
    public void Load(AppConfig cfg)
    {
        _loading++;
        try { LoadCore(cfg); }
        finally { _loading--; }
    }

    /// <summary>Copies this page's values onto <paramref name="current"/>, leaving other sections as they are.</summary>
    public abstract AppConfig ApplyTo(AppConfig current);

    protected abstract void LoadCore(AppConfig cfg);

    protected void RaiseEdited()
    {
        if (_loading == 0) Edited?.Invoke();
    }

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!SetField(ref field, value, name)) return false;
        if (_loading == 0) Edited?.Invoke();
        return true;
    }
}

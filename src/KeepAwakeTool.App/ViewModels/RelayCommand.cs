using System;
using System.Windows.Input;

namespace KeepAwakeTool.App.ViewModels;

/// <summary>Minimal ICommand that passes the CommandParameter (as a string) to an action.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<string?> _execute;

    public RelayCommand(Action<string?> execute) => _execute = execute;

    public event EventHandler? CanExecuteChanged { add { } remove { } }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => _execute(parameter?.ToString());
}

using System.Windows.Input;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Simple ICommand implementation.
/// </summary>
public sealed class RelayCommand : ICommand
{
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute    = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter)
    {
        _execute();
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>Forces the command to ask again whether it can be executed.</summary>
    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }

    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     A single action offered after the recording has been finished, for example
///     showing the file in the file manager or starting an external program.
/// </summary>
public sealed class PostRecordingActionOption : INotifyPropertyChanged
{
    public PostRecordingActionOption(string label, string description, Action execute)
    {
        Label       = label;
        Description = description;
        Execute     = execute;

        SelectCommand = new RelayCommand(() => IsSelected = true);
    }

    /// <summary>Friendly label shown in the list of actions.</summary>
    public string Label { get; }

    /// <summary>Short explanation of what the action does.</summary>
    public string Description { get; }

    /// <summary>Action performed when the option is confirmed.</summary>
    public Action Execute { get; }

    /// <summary>Command that marks the option as the current choice.</summary>
    public ICommand SelectCommand { get; }

    /// <summary>True when the option is the current choice of the user.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Marks the option as the current choice.</summary>
    internal void MarkSelected()
    {
        IsSelected = true;
    }

    /// <summary>Clears the choice of the option.</summary>
    internal void MarkUnselected()
    {
        IsSelected = false;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private bool _isSelected;
}

/// <summary>
///     Model of the dialog that asks what to do with the saved audio file.
/// </summary>
public sealed class PostRecordingActionViewModel : INotifyPropertyChanged
{
    public PostRecordingActionViewModel(string filePath, IEnumerable<PostRecordingActionOption> options)
    {
        FilePath = filePath;
        Options  = new ObservableCollection<PostRecordingActionOption>(options);

        // Pole jest wypełniane bezpośrednio, bo ustawienie właściwości wywołałoby
        // polecenie, które w tym momencie nie istnieje jeszcze.
        _selectedOption = Options.Count > 0 ? Options[0] : null;
        _selectedOption?.MarkSelected();

        foreach (var option in Options)
        {
            option.PropertyChanged += OnOptionChanged;
        }

        _confirmCommand = new RelayCommand(Confirm, () => SelectedOption is not null);
        CancelCommand   = new RelayCommand(Cancel);
    }

    /// <summary>Full path of the saved audio file.</summary>
    public string FilePath { get; }

    /// <summary>Available actions; the first one is the default choice.</summary>
    public ObservableCollection<PostRecordingActionOption> Options { get; }

    /// <summary>Currently selected action.</summary>
    public PostRecordingActionOption? SelectedOption
    {
        get => _selectedOption;
        set
        {
            // Pusta wartość jest ignorowana, bo lista wyboru zgłasza ją podczas
            // inicjalizacji i zabrałaby domyślnie zaznaczoną pierwszą pozycję.
            if (value is null || ReferenceEquals(_selectedOption, value))
            {
                return;
            }

            _selectedOption?.MarkUnselected();
            _selectedOption = value;
            _selectedOption?.MarkSelected();
            OnPropertyChanged();
            _confirmCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Message shown when the selected action could not be performed.</summary>
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (_errorMessage == value)
            {
                return;
            }

            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    /// <summary>True when the dialog was confirmed and the action was performed.</summary>
    public bool IsConfirmed { get; private set; }

    public ICommand ConfirmCommand => _confirmCommand;

    public ICommand CancelCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Cancel()
    {
        IsConfirmed = false;
    }

    private void Confirm()
    {
        var option = SelectedOption;
        if (option is null)
        {
            return;
        }

        try
        {
            option.Execute();
            ErrorMessage = null;
            IsConfirmed = true;
        }
        catch (Exception ex)
        {
            // Błąd akcji nie może zamknąć okna; użytkownik musi zobaczyć przyczynę
            // i spróbować ponownie albo anulować.
            ErrorMessage = ex.Message;
            IsConfirmed = false;
        }
    }

    /// <summary>
    ///     Keeps the choice exclusive: selecting one option clears the previous one.
    /// </summary>
    private void OnOptionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PostRecordingActionOption.IsSelected) || sender is not PostRecordingActionOption option)
        {
            return;
        }

        if (!option.IsSelected || ReferenceEquals(option, _selectedOption))
        {
            return;
        }

        _selectedOption?.MarkUnselected();
        _selectedOption = option;
        OnPropertyChanged(nameof(SelectedOption));
        _confirmCommand.RaiseCanExecuteChanged();
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private readonly RelayCommand _confirmCommand;
    private PostRecordingActionOption? _selectedOption;
    private string? _errorMessage;
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MeetingRecorder.Settings;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Model of the editor of external programs. The list is edited in the interface and
///     written to the configuration file, so the user never touches the file directly.
/// </summary>
public sealed class ExternalActionsEditorViewModel : INotifyPropertyChanged
{
    public ExternalActionsEditorViewModel(IEnumerable<ExternalAction>? actions = null)
    {
        Items = new ObservableCollection<ExternalActionItemViewModel>();

        if (actions is not null)
        {
            foreach (var action in actions)
            {
                Items.Add(new ExternalActionItemViewModel(action));
            }
        }

        // Pierwszy program jest zaznaczany od razu, więc pola edycji są od początku
        // aktywne i użytkownik nie musi klikać pozycji na liście.
        _selectedItem = Items.Count > 0 ? Items[0] : null;

        _addCommand    = new RelayCommand(Add);
        _removeCommand = new RelayCommand(Remove, () => SelectedItem is not null);
    }

    /// <summary>Configured programs shown in the editor.</summary>
    public ObservableCollection<ExternalActionItemViewModel> Items { get; }

    /// <summary>Currently edited program.</summary>
    public ExternalActionItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (ReferenceEquals(_selectedItem, value))
            {
                return;
            }

            _selectedItem = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelection));
            _removeCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>
    ///     True when a program is selected. The edit fields are disabled without a
    ///     selection, because there is nothing to edit then.
    /// </summary>
    public bool HasSelection => _selectedItem is not null;

    /// <summary>Message shown when the list contains an incorrect entry.</summary>
    public string? ValidationMessage
    {
        get => _validationMessage;
        set
        {
            if (_validationMessage == value)
            {
                return;
            }

            _validationMessage = value;
            OnPropertyChanged();
        }
    }

    /// <summary>True when the list can be saved in the configuration.</summary>
    public bool IsValid => Items.All(item => item.IsValid);

    public ICommand AddCommand => _addCommand;

    public ICommand RemoveCommand => _removeCommand;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Adds an empty program to the list and selects it.</summary>
    public void Add()
    {
        var item = new ExternalActionItemViewModel();
        Items.Add(item);
        SelectedItem = item;
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(IsValid));
    }

    /// <summary>Removes the selected program from the list.</summary>
    public void Remove()
    {
        var item = SelectedItem;
        if (item is null)
        {
            return;
        }

        Items.Remove(item);
        SelectedItem = Items.Count > 0 ? Items[0] : null;
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(IsValid));
    }

    /// <summary>Replaces the whole list with the given entries.</summary>
    public void ReplaceAll(IEnumerable<ExternalAction> actions)
    {
        Items.Clear();
        foreach (var action in actions)
        {
            Items.Add(new ExternalActionItemViewModel(action));
        }

        SelectedItem = Items.Count > 0 ? Items[0] : null;
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(IsValid));
    }

    /// <summary>
    ///     Validates the list and returns the entries to be written to the configuration.
    /// </summary>
    /// <param name="actions">Entries ready to be saved.</param>
    /// <param name="error">Description of the first problem found in the list.</param>
    /// <returns>True when every entry is correct.</returns>
    public bool TryBuildActions(out List<ExternalAction> actions, out string? error)
    {
        actions = new List<ExternalAction>();
        error   = null;

        foreach (var item in Items)
        {
            if (item.IsValid)
            {
                actions.Add(item.ToExternalAction());
                continue;
            }

            error = item.ValidationMessage;
            return false;
        }

        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private readonly RelayCommand _addCommand;
    private readonly RelayCommand _removeCommand;
    private ExternalActionItemViewModel? _selectedItem;
    private string? _validationMessage;
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;
using UniDesk.Helpers;
using UniDesk.Models;
using UniDesk.Services;

namespace UniDesk.ViewModels;

public partial class QuickNotesViewModel : ObservableObject
{
    private readonly INoteService _noteService;
    private readonly IQuickNoteService _quickNoteService;
    private readonly INotificationService _notificationService;
    private readonly ILocalizationService _localizationService;
    private readonly Func<double> _getPanelWidth;
    private readonly Func<QuickNote?, bool> _showEditor;
    private readonly bool _hasCustomEditor;
    private readonly Dictionary<int, QuickNoteEditorWindow> _openEditors = new();
    private readonly Action<string> _setClipboard;
    private int _notesLoadGeneration;
    private int _quickNotesLoadGeneration;

    public ObservableCollection<NoteItem> Notes { get; } = [];
    public ObservableCollection<QuickNote> QuickNotes { get; } = [];
    public bool HasQuickNotes => QuickNotes.Count > 0;

    public QuickNotesViewModel(
        INoteService noteService,
        IQuickNoteService quickNoteService,
        INotificationService notificationService,
        ILocalizationService localizationService,
        Func<double> getPanelWidth,
        Func<QuickNote?, bool>? showEditor = null,
        Action<string>? setClipboard = null)
    {
        _noteService = noteService;
        _quickNoteService = quickNoteService;
        _notificationService = notificationService;
        _localizationService = localizationService;
        _getPanelWidth = getPanelWidth;
        _hasCustomEditor = showEditor != null;
        _showEditor = showEditor ?? ShowEditor;
        _setClipboard = setClipboard ?? Clipboard.SetText;
    }

    [RelayCommand]
    private Task RefreshNotesAsync() => ReloadLegacyNotesAsync();

    [RelayCommand]
    private void NewNote()
    {
        var window = new NoteEditWindow(new NoteEditViewModel(_noteService, _localizationService))
        {
            Owner = App.Current.MainWindow
        };
        if (window.ShowDialog() == true) _ = ReloadLegacyNotesAsync();
    }

    [RelayCommand]
    private void EditNote(NoteItem? note)
    {
        if (note == null) return;
        var window = new NoteEditWindow(new NoteEditViewModel(_noteService, _localizationService, note))
        {
            Owner = App.Current.MainWindow
        };
        if (window.ShowDialog() == true) _ = ReloadLegacyNotesAsync();
    }

    [RelayCommand]
    private async Task DeleteNoteAsync(NoteItem? note)
    {
        if (note == null ||
            !_notificationService.ShowConfirmDialog(L("QuickNote.DeleteConfirm"), L("Dialog.DeleteConfirmTitle")))
        {
            return;
        }

        try
        {
            await _noteService.DeleteNoteAsync(note.Id);
            await ReloadLegacyNotesAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"QuickNotesViewModel.DeleteNoteAsync({note.Id})");
            _notificationService.ShowWarningMessage(L("Common.OperationFailed"));
        }
    }

    public async Task ReloadLegacyNotesAsync()
    {
        var generation = Interlocked.Increment(ref _notesLoadGeneration);
        try
        {
            var notes = await _noteService.GetAllNotesAsync();
            if (generation != _notesLoadGeneration) return;
            await ApplyOnUiAsync(() =>
            {
                Notes.Clear();
                foreach (var note in notes.OrderByDescending(item => item.UpdatedAt)) Notes.Add(note);
            });
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "QuickNotesViewModel.ReloadLegacyNotesAsync");
            if (generation == _notesLoadGeneration)
            {
                _notificationService.ShowWarningMessage(L("Common.OperationFailed"));
            }
        }
    }

    [RelayCommand]
    private void NewQuickNote()
    {
        if (_hasCustomEditor)
        {
            _showEditor(null);
            _ = ReloadAsync();
            return;
        }

        ShowModelessEditor(null);
    }

    [RelayCommand]
    private void EditQuickNote(QuickNote? note)
    {
        if (note == null) return;
        if (_hasCustomEditor)
        {
            _showEditor(note);
            _ = ReloadAsync();
            return;
        }

        ShowModelessEditor(note);
    }

    [RelayCommand]
    private async Task DeleteQuickNoteAsync(QuickNote? note)
    {
        if (note == null ||
            !_notificationService.ShowConfirmDialog(L("QuickNote.DeleteConfirm"), L("Dialog.DeleteConfirmTitle")))
        {
            return;
        }

        try
        {
            if (!await _quickNoteService.DeleteQuickNoteAsync(note.Id))
            {
                _notificationService.ShowWarningMessage(L("Common.OperationFailed"));
                return;
            }

            await ReloadAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"QuickNotesViewModel.DeleteQuickNoteAsync({note.Id})");
            _notificationService.ShowWarningMessage(L("Common.OperationFailed"));
        }
    }

    [RelayCommand]
    private async Task ToggleQuickNotePinnedAsync(QuickNote? note)
    {
        if (note == null) return;
        try
        {
            await _quickNoteService.SetPinnedAsync(note.Id, !note.IsPinned);
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"QuickNotesViewModel.TogglePinnedAsync({note.Id})");
            _notificationService.ShowWarningMessage(L("Common.OperationFailed"));
        }
    }

    [RelayCommand]
    private void CopyQuickNoteContent(QuickNote? note)
    {
        if (note == null) return;
        var text = string.IsNullOrWhiteSpace(note.Content) ? note.Title : note.Content;
        if (string.IsNullOrWhiteSpace(text))
        {
            _notificationService.ShowWarningMessage(L("QuickNote.ContentEmpty"));
            return;
        }

        try
        {
            _setClipboard(text);
            _notificationService.ShowSuccessMessage(L("Common.Copied"));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "QuickNotesViewModel.CopyQuickNoteContent");
            _notificationService.ShowWarningMessage(L("Common.CopyFailed"));
        }
    }

    public async Task ReloadAsync()
    {
        var generation = Interlocked.Increment(ref _quickNotesLoadGeneration);
        try
        {
            var notes = await _quickNoteService.GetAllQuickNotesAsync();
            if (generation != _quickNotesLoadGeneration) return;
            await ApplyOnUiAsync(() =>
            {
                QuickNotes.Clear();
                foreach (var note in notes.Take(5)) QuickNotes.Add(note);
                OnPropertyChanged(nameof(HasQuickNotes));
            });
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "QuickNotesViewModel.ReloadAsync");
            if (generation == _quickNotesLoadGeneration)
            {
                _notificationService.ShowWarningMessage(L("Common.OperationFailed"));
            }
        }
    }

    public async Task OpenSearchResultAsync(int noteId)
    {
        var note = await _quickNoteService.GetQuickNoteAsync(noteId);
        if (note == null)
        {
            return;
        }

        if (_hasCustomEditor)
        {
            if (_showEditor(note))
            {
                await ReloadAsync();
            }

            return;
        }

        ShowModelessEditor(note);
    }

    private void ShowModelessEditor(QuickNote? note)
    {
        if (note is { Id: > 0 } existing &&
            _openEditors.TryGetValue(existing.Id, out var activeWindow) &&
            activeWindow.IsLoaded)
        {
            activeWindow.Activate();
            activeWindow.Focus();
            return;
        }

        var viewModel = note == null
            ? new QuickNoteEditorViewModel(_quickNoteService, _notificationService, _localizationService)
            : new QuickNoteEditorViewModel(_quickNoteService, _notificationService, _localizationService, note);
        var window = new QuickNoteEditorWindow(viewModel, _getPanelWidth())
        {
            Owner = App.Current?.MainWindow,
            ShowInTaskbar = false
        };

        if (note is { Id: > 0 } tracked)
        {
            _openEditors[tracked.Id] = window;
        }

        window.Closed += (_, _) =>
        {
            if (note is { Id: > 0 } closedNote)
            {
                _openEditors.Remove(closedNote.Id);
            }

            _ = ReloadAsync();
        };
        window.Show();
        window.Activate();
    }

    private bool ShowEditor(QuickNote? note)
    {
        var viewModel = note == null
            ? new QuickNoteEditorViewModel(_quickNoteService, _notificationService, _localizationService)
            : new QuickNoteEditorViewModel(_quickNoteService, _notificationService, _localizationService, note);
        var window = new QuickNoteEditorWindow(viewModel, _getPanelWidth())
        {
            Owner = App.Current.MainWindow
        };
        return window.ShowDialog() == true;
    }

    private static async Task ApplyOnUiAsync(Action apply)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess()) apply();
        else await dispatcher.InvokeAsync(apply);
    }

    private string L(string key) => _localizationService.GetString(key);
}

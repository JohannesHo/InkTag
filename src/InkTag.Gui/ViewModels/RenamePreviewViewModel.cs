using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using InkTag.Core;
using InkTag.Core.Renaming;

namespace InkTag.Gui.ViewModels;

public class RenamePreviewViewModel : ObservableObject
{
    private readonly List<(string FilePath, ComicInfo Comic)> _sourceItems;
    private readonly InkTag.Core.Configuration.AppSettingsService? _settingsService;

    public ObservableCollection<RenameItemPreviewViewModel> Items { get; } = new();

    public IReadOnlyList<string> TemplatePresets { get; } = ComicFileRenamer.StandardTemplates
        .Concat(new[] { "Custom Template..." })
        .ToList();

    private int _selectedPresetIndex = 0;
    public int SelectedPresetIndex
    {
        get => _selectedPresetIndex;
        set
        {
            if (SetProperty(ref _selectedPresetIndex, value))
            {
                if (value >= 0 && value < TemplatePresets.Count - 1)
                {
                    TemplatePattern = TemplatePresets[value];
                }
                OnPropertyChanged(nameof(IsCustomPattern));
            }
        }
    }

    public bool IsCustomPattern => SelectedPresetIndex == TemplatePresets.Count - 1;

    private string _templatePattern = ComicFileRenamer.DefaultTemplate;
    public string TemplatePattern
    {
        get => _templatePattern;
        set
        {
            if (SetProperty(ref _templatePattern, value))
            {
                GeneratePreviews();
            }
        }
    }

    private bool _preserveScanInfo = false;
    public bool PreserveScanInfo
    {
        get => _preserveScanInfo;
        set
        {
            if (SetProperty(ref _preserveScanInfo, value))
            {
                GeneratePreviews();
            }
        }
    }

    private int _renameCount;
    public int RenameCount
    {
        get => _renameCount;
        set => SetProperty(ref _renameCount, value);
    }

    private int _unchangedCount;
    public int UnchangedCount
    {
        get => _unchangedCount;
        set => SetProperty(ref _unchangedCount, value);
    }

    private int _collisionCount;
    public int CollisionCount
    {
        get => _collisionCount;
        set => SetProperty(ref _collisionCount, value);
    }

    private string _statusMessage = "Ready to rename";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool CanExecuteRename => Items.Any(i => i.IsSelected && i.HasChange && !i.HasCollision);

    public RenamePreviewViewModel(IEnumerable<(string FilePath, ComicInfo Comic)> items,
        InkTag.Core.Configuration.AppSettingsService? settingsService = null)
    {
        _sourceItems = items.ToList();
        _settingsService = settingsService ?? new InkTag.Core.Configuration.AppSettingsService();
        RestorePersistedTemplate();
        GeneratePreviews();
    }

    /// <summary>
    /// Pre-selects the template used in the previous session: an exact preset match
    /// selects that preset; anything else (e.g. a hand-written pattern) restores the
    /// "Custom Template..." selection with the saved pattern in the text box.
    /// </summary>
    private void RestorePersistedTemplate()
    {
        string saved = _settingsService?.Settings.RenamePreviewTemplate ?? string.Empty;
        if (string.IsNullOrWhiteSpace(saved))
        {
            return;
        }

        int presetIndex = -1;
        for (int i = 0; i < TemplatePresets.Count - 1; i++)
        {
            if (string.Equals(TemplatePresets[i], saved, StringComparison.Ordinal))
            {
                presetIndex = i;
                break;
            }
        }

        // Assign backing fields directly: the public setters regenerate previews,
        // which would run twice before the initial GeneratePreviews() call.
        _selectedPresetIndex = presetIndex >= 0 ? presetIndex : TemplatePresets.Count - 1;
        _templatePattern = saved;
    }

    /// <summary>
    /// Persists the current template so the Rename dialog reopens with it next session.
    /// Called when the user commits a rename.
    /// </summary>
    public void SaveTemplatePreference()
    {
        if (_settingsService == null)
        {
            return;
        }

        _settingsService.Settings.RenamePreviewTemplate = _templatePattern;
        _settingsService.SaveSettings();
    }

    public void GeneratePreviews()
    {
        Items.Clear();

        var previews = ComicFileRenamer.PreviewBatchRename(_sourceItems, TemplatePattern, PreserveScanInfo);
        foreach (var p in previews)
        {
            var vm = new RenameItemPreviewViewModel(p);
            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(RenameItemPreviewViewModel.IsSelected))
                {
                    UpdateCounts();
                }
            };
            Items.Add(vm);
        }

        UpdateCounts();
    }

    public void UpdateCounts()
    {
        RenameCount = Items.Count(i => i.IsSelected && i.HasChange && !i.HasCollision);
        UnchangedCount = Items.Count(i => !i.HasChange);
        CollisionCount = Items.Count(i => i.HasCollision);
        OnPropertyChanged(nameof(CanExecuteRename));
        StatusMessage = $"{RenameCount} file(s) to rename, {UnchangedCount} unchanged, {CollisionCount} collision(s).";
    }

    public async Task<RenameBatchResult> ExecuteRenameAsync()
    {
        var targetPreviews = Items.Where(i => i.IsSelected).Select(i => i.Preview).ToList();

        var result = await Task.Run(() =>
        {
            return ComicFileRenamer.ExecuteBatchRename(targetPreviews);
        });

        SaveTemplatePreference();
        return result;
    }
}

using System;
using System.IO;
using InkTag.Core;
using InkTag.Core.Configuration;
using InkTag.Core.Renaming;
using InkTag.Gui.ViewModels;
using Xunit;

namespace InkTag.Tests;

/// <summary>
/// Regression tests for the rename dialog forgetting its template between sessions:
/// the last used pattern (preset or custom) must be restored on open and persisted
/// when the user commits a rename.
/// </summary>
public class RenamePreviewTemplatePersistenceTests : IDisposable
{
    private const string CustomTemplate = "{Series} #{Number:3} ({Year})[{Publisher}]";

    private readonly string _settingsPath;

    public RenamePreviewTemplatePersistenceTests()
    {
        _settingsPath = Path.Combine(Path.GetTempPath(), $"inktag_rename_tpl_{Guid.NewGuid():N}.json");
    }

    public void Dispose()
    {
        if (File.Exists(_settingsPath))
        {
            File.Delete(_settingsPath);
        }
    }

    private static (string FilePath, ComicInfo Comic) SampleItem(string series, int number) =>
        ($"/library/{series} #{number}.cbz", new ComicInfo { Series = series, Number = number.ToString() });

    [Fact]
    public void Ctor_RestoresPersistedCustomTemplate()
    {
        var seed = new AppSettingsService(_settingsPath);
        seed.Settings.RenamePreviewTemplate = CustomTemplate;
        seed.SaveSettings();

        var vm = new RenamePreviewViewModel(
            new[] { SampleItem("Solo Leveling", 4) },
            new AppSettingsService(_settingsPath));

        Assert.Equal(CustomTemplate, vm.TemplatePattern);
        Assert.True(vm.IsCustomPattern);
    }

    [Fact]
    public void Ctor_RestoresPersistedPresetSelection()
    {
        string preset = ComicFileRenamer.StandardTemplates[1];
        var seed = new AppSettingsService(_settingsPath);
        seed.Settings.RenamePreviewTemplate = preset;
        seed.SaveSettings();

        var vm = new RenamePreviewViewModel(
            new[] { SampleItem("Solo Leveling", 4) },
            new AppSettingsService(_settingsPath));

        Assert.Equal(preset, vm.TemplatePattern);
        Assert.False(vm.IsCustomPattern);
    }

    [Fact]
    public void Ctor_WithoutPersistedTemplate_FallsBackToDefault()
    {
        var vm = new RenamePreviewViewModel(
            new[] { SampleItem("Solo Leveling", 4) },
            new AppSettingsService(_settingsPath));

        Assert.Equal(ComicFileRenamer.DefaultTemplate, vm.TemplatePattern);
        Assert.Equal(0, vm.SelectedPresetIndex);
        Assert.False(vm.IsCustomPattern);
    }

    [Fact]
    public void SaveTemplatePreference_RoundTripsThroughSettingsFile()
    {
        var vm = new RenamePreviewViewModel(
            new[] { SampleItem("Solo Leveling", 4) },
            new AppSettingsService(_settingsPath));
        vm.TemplatePattern = CustomTemplate;

        vm.SaveTemplatePreference();

        var reloaded = new AppSettingsService(_settingsPath);
        Assert.Equal(CustomTemplate, reloaded.Settings.RenamePreviewTemplate);
    }
}

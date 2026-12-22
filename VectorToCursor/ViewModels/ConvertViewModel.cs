using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VectorToCursor.Conversion;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;
using VectorToCursor.Saving;
using VectorToCursor.Services.Launching;
using VectorToCursor.Services.Navigation;
using VectorToCursor.Services.Notifications;
using VectorToCursor.Services.Settings;
using VectorToCursor.Services.Storage;

namespace VectorToCursor.ViewModels;

internal sealed partial class ConvertViewModel : ViewModelBase
{
    private const string SvgExtension = ".svg";
    private const string ZipName = "cursors.zip";
    private const int MaximumListedNames = 4;

    private readonly ISvgLoader _svgLoader;
    private readonly ICursorSaver _cursorSaver;
    private readonly IStorageService _storageService;
    private readonly ISettingsService _settingsService;
    private readonly INavigationService _navigationService;
    private readonly INotificationService _notificationService;
    private readonly ILauncherService _launcherService;
    private CancellationTokenSource? _saving;
    private SaveProgress? _progress;
    private bool _isAskingForHotspot;

    public ConvertViewModel(ISvgLoader svgLoader, ICursorSaver cursorSaver, IStorageService storageService, ISettingsService settingsService, INavigationService navigationService, INotificationService notificationService, ILauncherService launcherService, PlatformFeatures platformFeatures)
        : base(notificationService)
    {
        _svgLoader = svgLoader;
        _cursorSaver = cursorSaver;
        _storageService = storageService;
        _settingsService = settingsService;
        _navigationService = navigationService;
        _notificationService = notificationService;
        _launcherService = launcherService;
        PlatformFeatures = platformFeatures;

        FrameRate = settingsService.Current.Output.FrameRate;
        settingsService.Changed += (_, settings) => ApplyOutputOptions(settings.Output);
        RebuildPreviews();
    }

    public PlatformFeatures PlatformFeatures { get; }

    public ObservableCollection<CursorFileViewModel> Files { get; } = [];

    /// <summary>The selected cursor in every size that will be saved.</summary>
    public ObservableCollection<SizePreview> Previews { get; } = [];

    [ObservableProperty]
    public partial FrameRate FrameRate { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveSelectedLabel))]
    [NotifyPropertyChangedFor(nameof(CanSaveSelected))]
    [NotifyCanExecuteChangedFor(nameof(SaveSelectedCommand))]
    public partial CursorFileViewModel? SelectedFile { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    [NotifyPropertyChangedFor(nameof(CanSaveSelected))]
    [NotifyCanExecuteChangedFor(nameof(SaveSelectedCommand))]
    public partial bool IsSaving { get; private set; }

    [ObservableProperty]
    public partial double SavedFraction { get; private set; }

    public bool HasFiles => Files.Count > 0;

    public bool IsEmpty => Files.Count == 0;

    public bool CanSaveSelected => SelectedFile?.IsUsable == true && !IsSaving;

    public bool HasUsableFiles => Files.Any(file => file.IsUsable);

    public string SaveSelectedLabel => $"Save {SelectedFile?.CursorName}";

    public string Summary => IsSaving && _progress is not null ? DescribeProgress(_progress) : DescribeFiles();

    /// <summary>Adds the SVG files among <paramref name="items"/>; one that is already listed is reloaded and keeps its hotspot.</summary>
    public Task AddAsync(IEnumerable<IStorageItem> items) => RunGuardedAsync(async () =>
    {
        ArgumentNullException.ThrowIfNull(items);

        List<IStorageItem> added = [.. items];
        List<IStorageFile> svgFiles = [.. added.OfType<IStorageFile>().Where(file => Path.GetExtension(file.Name).Equals(SvgExtension, StringComparison.OrdinalIgnoreCase))];
        if (svgFiles.Count < added.Count)
            _notificationService.ShowWarning("Only SVG files can be added", $"Skipped: {CountText.ListOf([.. added.Except(svgFiles).Select(item => item.Name)], MaximumListedNames)}.");

        bool isFirst = true;
        foreach (IStorageFile file in svgFiles)
        {
            await RunGuardedAsync(async () =>
            {
                CursorFileViewModel loaded = await LoadAsync(file);
                AddOrReplace(loaded);
                if (isFirst)
                    SelectedFile = loaded;
                isFirst = false;
            });
        }
    });

    public Task AddAsync(IEnumerable<string> paths) => RunGuardedAsync(async () => await AddAsync(await _storageService.GetFilesAsync(paths)));

    [RelayCommand]
    private Task ChooseFiles() => RunGuardedWithPickerAsync(async () => await AddAsync(await _storageService.PickSvgFilesAsync()));

    [RelayCommand]
    private void Remove(CursorFileViewModel file)
    {
        int index = Files.IndexOf(file);
        if (index < 0)
            return;

        if (SelectedFile == file)
            SelectedFile = Files.ElementAtOrDefault(index + 1) ?? Files.ElementAtOrDefault(index - 1);
        file.PropertyChanged -= OnFileChanged;
        Files.RemoveAt(index);
        file.Dispose();
        NotifyFilesChanged();
    }

    [RelayCommand]
    private void ChangeSizes() => _navigationService.Navigate(AppPage.Output);

    [RelayCommand(CanExecute = nameof(CanSaveSelected))]
    private Task SaveSelected() => SaveAsync(SelectedFile is null ? [] : [SelectedFile], async files =>
        await _storageService.PickCursorFileToSaveAsync(files[0].CursorName) is IStorageFile file ? new SingleFileTarget(file) : null);

    [RelayCommand]
    private Task SaveNextToSvgFiles() => SaveAsync(Files, _ => Task.FromResult<ISaveTarget?>(new SourceFolderTarget()));

    [RelayCommand]
    private Task SaveToFolder() => SaveAsync(Files, async _ =>
        await _storageService.PickFolderToSaveToAsync() is IStorageFolder folder ? new FolderTarget(folder) : null);

    [RelayCommand]
    private Task SaveAsZip() => SaveAsync(Files, async _ =>
        await _storageService.PickZipFileToSaveAsync(ZipName) is IStorageFile file ? new ZipArchiveTarget(file) : null);

    [RelayCommand]
    private void CancelSaving() => _saving?.Cancel();

    partial void OnSelectedFileChanged(CursorFileViewModel? value) => UpdatePreviewHotspots();

    private async Task<CursorFileViewModel> LoadAsync(IStorageFile file)
    {
        SvgSource source = new(file.Name, await file.ReadAllBytesAsync(), file.TryGetLocalPath());
        return await BackgroundWork.RunAsync(() => Task.FromResult(CursorFileViewModel.Load(_svgLoader, source)));
    }

    private void AddOrReplace(CursorFileViewModel file)
    {
        file.PropertyChanged += OnFileChanged;
        if (Files.FirstOrDefault(existing => existing.IsSameFileAs(file.Source)) is CursorFileViewModel older)
        {
            file.TakeHotspotFrom(older);
            older.PropertyChanged -= OnFileChanged;
            Files[Files.IndexOf(older)] = file;
            if (SelectedFile == older || SelectedFile is null)
                SelectedFile = file;
            older.Dispose();
        }
        else
        {
            Files.Add(file);
        }
        NotifyFilesChanged();
    }

    private void OnFileChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CursorFileViewModel.Hotspot))
            return;

        OnPropertyChanged(nameof(Summary));
        if (sender == SelectedFile)
            UpdatePreviewHotspots();
        if (_isAskingForHotspot)
            _notificationService.Clear();
        _isAskingForHotspot = false;
    }

    private void NotifyFilesChanged()
    {
        OnPropertyChanged(nameof(HasFiles));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasUsableFiles));
        OnPropertyChanged(nameof(Summary));
    }

    private void ApplyOutputOptions(OutputOptions options)
    {
        FrameRate = options.FrameRate;
        if (!Previews.Select(preview => preview.Size).SequenceEqual(options.Sizes.Values))
            RebuildPreviews();
        OnPropertyChanged(nameof(Summary));
    }

    private void RebuildPreviews()
    {
        Previews.Clear();
        foreach (int size in _settingsService.Current.Output.Sizes.Values)
            Previews.Add(new SizePreview(size));
        UpdatePreviewHotspots();
    }

    private void UpdatePreviewHotspots()
    {
        foreach (SizePreview preview in Previews)
            preview.Hotspot = SelectedFile is { Artwork: ISvgArtwork artwork, Hotspot: SvgPoint hotspot } ? SquareFit.Create(artwork.Bounds, preview.Size).MapHotspot(hotspot) : null;
    }

    private Task SaveAsync(IReadOnlyList<CursorFileViewModel> files, Func<IReadOnlyList<CursorFileViewModel>, Task<ISaveTarget?>> chooseTarget) => RunGuardedWithPickerAsync(async () =>
    {
        List<CursorFileViewModel> usable = [.. files.Where(file => file.IsUsable)];
        if (IsSaving || usable.Count == 0 || AskForMissingHotspot(usable) || await chooseTarget(usable) is not ISaveTarget target)
            return;

        using CancellationTokenSource saving = new();
        _saving = saving;
        ShowProgress(new SaveProgress(usable[0].Name, null, 0));
        IsSaving = true;
        try
        {
            SaveReport report = await _cursorSaver.SaveAsync(
                [.. usable.Select(file => new SaveJob(file.Source, file.Hotspot.GetValueOrDefault()))], _settingsService.Current.Output, target, new Progress<SaveProgress>(ShowProgress), saving.Token);
            ShowReport(report, target.FolderPath);
        }
        catch (OperationCanceledException)
        {
            _notificationService.ShowInfo("Saving canceled", "Cursors that were already finished may have been saved.");
        }
        finally
        {
            _saving = null;
            IsSaving = false;
        }
    });

    private bool AskForMissingHotspot(List<CursorFileViewModel> files)
    {
        if (files.FirstOrDefault(file => file.NeedsHotspot) is not CursorFileViewModel missing)
            return false;

        SelectedFile = missing;
        _navigationService.Navigate(AppPage.Convert);
        _notificationService.Clear();
        _notificationService.ShowWarning($"{missing.Name} needs a hotspot", "Click the artwork where the cursor points, then save again.");
        _isAskingForHotspot = true;
        return true;
    }

    private void ShowProgress(SaveProgress progress)
    {
        _progress = progress;
        SavedFraction = progress.Fraction;
        OnPropertyChanged(nameof(Summary));
    }

    private void ShowReport(SaveReport report, string? folderPath)
    {
        _notificationService.Clear();
        NotificationAction? openFolder = folderPath is null || report.SavedNames.Count == 0 ? null : new NotificationAction("Open folder", () => _ = RunGuardedAsync(() => _launcherService.OpenFolderAsync(folderPath)));
        if (report.SavedNames.Count > 0)
        {
            string title = report.SavedNames.Count == 1 ? $"{report.SavedNames[0]} saved" : $"{report.SavedNames.Count} cursors saved";
            _notificationService.ShowSuccess(title, report.SavedNames.Count == 1 ? "" : CountText.ListOf(report.SavedNames, MaximumListedNames), openFolder);
        }
        if (report.Failures.Count > 0)
            _notificationService.ShowError($"{CountText.Of(report.Failures.Count, "file", "files")} couldn't be saved", string.Join('\n', report.Failures.Select(failure => $"{failure.SvgName}: {failure.Reason}")));
    }

    private static string DescribeProgress(SaveProgress progress) =>
        progress.Frames is FrameProgress frames ? $"Rendering {progress.SvgName}, frame {frames.FinishedFrames} of {frames.FrameCount}" : $"Rendering {progress.SvgName}";

    private string DescribeFiles()
    {
        int broken = Files.Count(file => file.HasProblem);
        int unset = Files.Count(file => file.NeedsHotspot);
        List<string> parts = [CountText.Of(Files.Count - broken, "cursor", "cursors"), CountText.Of(_settingsService.Current.Output.Sizes.Values.Count, "size", "sizes")];
        if (unset > 0)
            parts.Add(CountText.Of(unset, "still needs a hotspot", "still need a hotspot"));
        if (broken > 0)
            parts.Add(CountText.Of(broken, "file can't be converted", "files can't be converted"));
        return string.Join(" · ", parts);
    }
}

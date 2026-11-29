using BmsDiv.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;

namespace BmsDiv.App;

public sealed record GroupRow(string Name, int Count)
{
    public string CountText => Count.ToString();
}

public sealed partial class MainWindow : Window
{
    private static readonly string[] Extensions = [".bms", ".bme", ".bml", ".pms"];
    private readonly Labels labels = new();
    private readonly AudioPreview preview = new();
    private Grouping? grouping;
    private MidiCapability? midi;
    private bool ready, updating, busy, loading;
    private (int Start, int Length)? smartSelection;

    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(Math.Min(1180, area.Width), Math.Min(780, area.Height)));
        Closed += (_, _) =>
        {
            ResetChartPreview(discardAudio: true);
            preview.Dispose();
        };
        AddShortcut(VirtualKey.O, VirtualKeyModifiers.Control, () => _ = OpenAsync());
        AddShortcut(VirtualKey.Z, VirtualKeyModifiers.Control, () => OnUndo(this, new()));
        AddShortcut(VirtualKey.Y, VirtualKeyModifiers.Control, () => OnRedo(this, new()));
        AddShortcut(VirtualKey.F2, VirtualKeyModifiers.None, () => _ = RenameAsync());
        AddShortcut(VirtualKey.Delete, VirtualKeyModifiers.None, Disband, () => FocusInside(Groups));
        ready = true;
        Language.SelectedIndex = labels.Language switch { "zh" => 0, "ja" => 1, _ => 2 };
        ApplyLabels();
    }

    private GroupRow[] SelectedGroups => Groups.SelectedItems.OfType<GroupRow>().ToArray();
    private string? CurrentGroup => (Groups.SelectedItem as GroupRow)?.Name;

    private void ApplyLabels()
    {
        WorkspaceTitle.Text = labels["Workspace"];
        AutomationProperties.SetName(Language, labels["Language"]);
        OpenChart.Content = labels["Open"];
        Config.Content = labels["Config"];
        ImportGroups.Text = labels["Import"];
        ExportGroups.Text = labels["ExportJson"];
        Search.PlaceholderText = labels["Search"];
        AutomationProperties.SetName(Search, labels["Search"]);
        GroupMatches.Content = labels["GroupMatches"];
        GroupRemaining.Content = labels["GroupRemaining"];
        ToolTipService.SetToolTip(Undo, labels["Undo"]);
        ToolTipService.SetToolTip(Redo, labels["Redo"]);
        AutomationProperties.SetName(Undo, labels["Undo"]);
        AutomationProperties.SetName(Redo, labels["Redo"]);
        AutomationProperties.SetName(Pending, labels["Pending"]);
        AutomationProperties.SetName(Groups, labels["Groups"]);
        AutomationProperties.SetName(Detail, labels["Detail"]);
        MovePending.Content = MoveDetail.Content = labels["Move"];
        RemoveDetail.Content = labels["Remove"];
        GroupActions.Content = labels["Actions"];
        RenameGroup.Text = labels["Rename"];
        MergeGroups.Text = labels["Merge"];
        DisbandGroup.Text = labels["Disband"];
        IncludeMidi.Content = labels["IncludeMidi"];
        Export.Content = labels["Export"];
        ExportBms.Text = labels["ExportBms"];
        ExportRpp.Text = "REAPER (.rpp)";
        ExportDawProject.Text = "DAWproject";
        ExportMidi.Text = "MIDI (.mid)";
        UpdateControls();
    }

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!ready || Language.SelectedItem is not ComboBoxItem { Tag: string language })
            return;
        labels.Language = language;
        ApplyLabels();
    }

    private void UpdateControls()
    {
        if (!ready)
            return;
        var loaded = grouping is not null;
        var active = loaded && !busy;
        var hasGroups = grouping?.Groups.Count > 0;
        var canMidi = midi?.Timed > 0;
        var remaining = grouping?.Remaining.Count() ?? 0;
        var visible = Pending.Items.Count;
        var name = CurrentGroup;
        ChartName.Text = grouping is null ? labels["NoChart"] : Path.GetFileName(grouping.Chart.Path);
        ChartSummary.Text = grouping is null ? labels["Drop"] : labels.Format("ChartSummary",
            grouping.Chart.Keysounds.Count, grouping.Chart.InitialBpm, grouping.Chart.Encoding.WebName);
        UpdateBranchSummary(grouping?.Chart);
        ToolTipService.SetToolTip(ChartName, grouping?.Chart.Path);
        Status.Text = busy ? labels[loading ? "Loading" : "Working"] : midi is null ? labels["Ready"] :
            midi.Total == 0 ? labels["NoChartSounds"] : canMidi || midi.OneShots > 0
                ? labels.Format("MidiStats", midi.Timed, midi.Total, midi.OneShots) : labels["NoMidi"];
        ToolTipService.SetToolTip(Status, Status.Text);
        PendingTitle.Text = $"{labels["Pending"]} · {(visible == remaining ? $"{remaining}" : $"{visible}/{remaining}")}";
        GroupsTitle.Text = $"{labels["Groups"]} · {grouping?.Groups.Count ?? 0}";
        DetailTitle.Text = name is null ? labels["Detail"] : $"{name} · {Detail.Items.Count}";
        ToolTipService.SetToolTip(DetailTitle, name);
        PendingEmpty.Text = labels[!loaded ? "NoChart" : grouping!.Chart.Keysounds.Count == 0 ? "NoChartSounds" :
            remaining == 0 ? "AllGrouped" : "NoMatches"];
        GroupsEmpty.Text = labels[loaded ? "NoGroups" : "NoChart"];
        DetailEmpty.Text = labels["SelectGroup"];
        PendingEmpty.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        GroupsEmpty.Visibility = hasGroups ? Visibility.Collapsed : Visibility.Visible;
        DetailEmpty.Visibility = name is null ? Visibility.Visible : Visibility.Collapsed;

        OpenChart.IsEnabled = !busy;
        Config.IsEnabled = Search.IsEnabled = Pending.IsEnabled = Groups.IsEnabled = Detail.IsEnabled = active;
        Export.IsEnabled = active;
        ExportBms.IsEnabled = ExportRpp.IsEnabled = ExportGroups.IsEnabled = active && hasGroups;
        ExportMidi.IsEnabled = IncludeMidi.IsEnabled = active && canMidi;
        GroupMatches.IsEnabled = active && !string.IsNullOrWhiteSpace(Search.Text) && visible > 0;
        GroupRemaining.IsEnabled = active && remaining > 0;
        Undo.IsEnabled = active && grouping!.CanUndo;
        Redo.IsEnabled = active && grouping!.CanRedo;
        MovePending.IsEnabled = active && Pending.SelectedItems.Count > 0;
        MoveDetail.IsEnabled = RemoveDetail.IsEnabled = active && Detail.SelectedItems.Count > 0;
        GroupActions.IsEnabled = DisbandGroup.IsEnabled = active && name is not null;
        RenameGroup.IsEnabled = active && SelectedGroups.Length == 1;
        MergeGroups.IsEnabled = active && SelectedGroups.Length > 1;
        Progress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        Progress.IsActive = busy;
        UpdateChartPreviewControls();
    }

    private void Refresh(string? selectedGroup = null)
    {
        var current = selectedGroup ?? CurrentGroup;
        updating = true;
        Groups.ItemsSource = grouping?.Groups.Select(group => new GroupRow(group.Key, group.Value.Count)).ToArray();
        Groups.SelectedItem = Groups.Items.OfType<GroupRow>().FirstOrDefault(row => row.Name == current)
            ?? Groups.Items.OfType<GroupRow>().FirstOrDefault();
        RefreshPending();
        RefreshDetail();
        updating = false;
        UpdateControls();
    }

    private void RefreshPending()
    {
        var search = Search.Text.Trim();
        Pending.ItemsSource = grouping?.Remaining.Where(sound => sound.Stem.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    private void RefreshDetail()
    {
        var name = CurrentGroup;
        Detail.ItemsSource = grouping is not null && name is not null && grouping.Groups.TryGetValue(name, out var ids)
            ? ids.Select(id => grouping.Chart.Keysounds[id]).ToArray() : null;
    }

    private async void OnOpen(object sender, RoutedEventArgs args) => await OpenAsync();

    private async Task OpenAsync()
    {
        if (busy)
            return;
        try
        {
            var picker = new FileOpenPicker();
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            foreach (var extension in Extensions)
                picker.FileTypeFilter.Add(extension);
            if (await picker.PickSingleFileAsync() is { } file)
                await LoadAsync(file.Path);
        }
        catch (Exception error) { Show(labels["Error"], error.Message, InfoBarSeverity.Error); }
    }

    private async Task LoadAsync(string path, bool switchVariant = false)
    {
        if (busy)
            return;
        Feedback.IsOpen = false;
        loading = true;
        await RunAsync(async () =>
        {
            var variants = switchVariant && chartVariants is not null ? chartVariants
                : await Task.Run(() => ChartVariantSet.Open(path, Extensions));
            var chart = await ParseChartAsync(variants, path, switchVariant ? grouping?.Chart : null);
            if (chart is null || ReferenceEquals(chart, grouping?.Chart))
                return;
            if (switchVariant && grouping is not null)
                variants.Remember(grouping);
            var loaded = await Task.Run(() =>
            {
                return (new Grouping(chart, switchVariant ? variants.AssignmentsFor(chart) : null), Midi.Inspect(chart));
            });
            preview.Stop();
            ResetChartPreview(discardAudio: true);
            chartVariants = variants;
            (grouping, midi) = loaded;
            updating = true;
            if (!switchVariant)
            {
                Search.Text = "";
                IncludeMidi.IsChecked = true;
            }
            smartSelection = null;
            Refresh();
        });
        loading = false;
        UpdateControls();
    }

    private void OnDragOver(object sender, DragEventArgs args)
    {
        args.AcceptedOperation = !busy && args.DataView.Contains(StandardDataFormats.StorageItems)
            ? DataPackageOperation.Copy : DataPackageOperation.None;
    }

    private async void OnDrop(object sender, DragEventArgs args)
    {
        if (busy || !args.DataView.Contains(StandardDataFormats.StorageItems))
            return;
        try
        {
            var files = await args.DataView.GetStorageItemsAsync();
            if (files.OfType<StorageFile>().FirstOrDefault(file => Extensions.Contains(file.FileType, StringComparer.OrdinalIgnoreCase)) is { } chart)
                await LoadAsync(chart.Path);
        }
        catch (Exception error) { Show(labels["Error"], error.Message, InfoBarSeverity.Error); }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs args)
    {
        if (!ready || updating)
            return;
        smartSelection = null;
        RefreshPending();
        UpdateControls();
    }

    private void OnSearchKey(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Enter)
        {
            OnGroupMatches(sender, args);
            args.Handled = true;
        }
        else if (args.Key == VirtualKey.Back && smartSelection is { } selection
            && selection == (Search.SelectionStart, Search.SelectionLength))
        {
            Search.Text = Search.Text.Remove(selection.Start, selection.Length);
            SelectSearchSuffix();
            args.Handled = true;
        }
        else
            smartSelection = null;
    }

    private void SelectSearchSuffix()
    {
        var start = Math.Max(0, Search.Text.LastIndexOfAny(['_', '-', ' ']));
        var length = Search.Text.Length - start;
        Search.Select(start, length);
        smartSelection = length > 0 ? (start, length) : null;
    }

    private void OnGroupMatches(object sender, RoutedEventArgs args)
    {
        if (busy || grouping?.GroupBySearch(Search.Text) != true)
            return;
        var name = Search.Text.Trim();
        Search.Text = "";
        Refresh(name);
    }

    private void OnGroupRemaining(object sender, RoutedEventArgs args)
    {
        if (!busy && grouping?.GroupRemaining() == true)
            Refresh(grouping.Groups.Keys.Last());
    }

    private void OnUndo(object sender, RoutedEventArgs args)
    {
        if (!busy && grouping?.Undo() == true)
            Refresh();
    }

    private void OnRedo(object sender, RoutedEventArgs args)
    {
        if (!busy && grouping?.Redo() == true)
            Refresh();
    }

    private void OnGroupSelection(object sender, SelectionChangedEventArgs args)
    {
        if (!ready || updating)
            return;
        RefreshDetail();
        UpdateControls();
    }

    private void OnSoundSelection(object sender, SelectionChangedEventArgs args)
    {
        if (ready && !updating)
            UpdateControls();
    }

    private async void OnSoundClick(object sender, ItemClickEventArgs args)
    {
        if (args.ClickedItem is Keysound sound)
            await PlayAsync(sound);
    }

    private async Task PlayAsync(Keysound sound)
    {
        PauseChartForKeysound();
        try { await preview.PlayAsync(sound.Path); }
        catch (Exception error) { Show(labels["PreviewError"], $"{sound.Name} · {error.Message}", InfoBarSeverity.Warning); }
    }

    private async void OnSoundPointer(object sender, PointerRoutedEventArgs args)
    {
        var list = (ListView)sender;
        if (args.GetCurrentPoint(list).Properties.IsMiddleButtonPressed
            && Ancestor<ListViewItem>(args.OriginalSource) is { Content: Keysound sound })
        {
            Search.Text = sound.Stem;
            Search.Focus(FocusState.Programmatic);
            SelectSearchSuffix();
            args.Handled = true;
            await PlayAsync(sound);
        }
    }

    private void OnSoundRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        var list = (ListView)sender;
        if (Ancestor<ListViewItem>(args.OriginalSource) is not { Content: Keysound sound } row)
            return;
        if (!list.SelectedItems.Contains(sound))
            list.SelectedItem = sound;
        ShowMoveMenu(row, list);
        args.Handled = true;
    }

    private void OnGroupRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        if (Ancestor<ListViewItem>(args.OriginalSource) is not { Content: GroupRow group } row)
            return;
        if (!Groups.SelectedItems.Contains(group))
            Groups.SelectedItem = group;
        var menu = new MenuFlyout();
        if (SelectedGroups.Length == 1)
            menu.Items.Add(Command("Rename", RenameAsync));
        else
            menu.Items.Add(Command("Merge", MergeAsync));
        menu.Items.Add(Command("Disband", () => { Disband(); return Task.CompletedTask; }));
        menu.ShowAt(row);
        args.Handled = true;
    }

    private void OnMoveButton(object sender, RoutedEventArgs args) =>
        ShowMoveMenu((Button)sender, ReferenceEquals(sender, MovePending) ? Pending : Detail);

    private void ShowMoveMenu(FrameworkElement anchor, ListView list)
    {
        if (grouping is null || busy)
            return;
        var ids = list.SelectedItems.OfType<Keysound>().Select(sound => sound.Id).ToArray();
        if (ids.Length == 0)
            return;
        var menu = new MenuFlyout();
        menu.Items.Add(Command("NewGroup", async () =>
        {
            var name = await AskName("NewGroup");
            if (name is not null && grouping.Move(ids, name))
                Refresh(name);
        }));
        var targets = grouping.Groups.Keys.Where(name => list == Pending || name != CurrentGroup).ToArray();
        if (targets.Length > 0)
            menu.Items.Add(Command("ExistingGroup", async () =>
            {
                var choices = new ComboBox { ItemsSource = targets, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
                var dialog = Dialog("ExistingGroup", choices);
                if (await dialog.ShowAsync() == ContentDialogResult.Primary && choices.SelectedItem is string name && grouping.Move(ids, name))
                    Refresh(name);
            }));
        if (list == Detail)
            menu.Items.Add(Command("Remove", () => { OnRemove(this, new()); return Task.CompletedTask; }));
        menu.ShowAt(anchor);
    }

    private async void OnRename(object sender, RoutedEventArgs args) => await RenameAsync();
    private async void OnMerge(object sender, RoutedEventArgs args) => await MergeAsync();
    private void OnDisband(object sender, RoutedEventArgs args) => Disband();

    private async Task RenameAsync()
    {
        if (busy || grouping is null || SelectedGroups is not [var group])
            return;
        var name = await AskName("Rename", group.Name);
        if (name is not null && grouping.Merge([group.Name], name))
            Refresh(name);
    }

    private async Task MergeAsync()
    {
        var groups = SelectedGroups;
        if (busy || grouping is null || groups.Length < 2)
            return;
        var name = await AskName("Merge", groups[0].Name);
        if (name is not null && grouping.Merge(groups.Select(row => row.Name), name))
            Refresh(name);
    }

    private void Disband()
    {
        if (!busy && grouping?.Disband(SelectedGroups.Select(row => row.Name)) == true)
            Refresh();
    }

    private void OnRemove(object sender, RoutedEventArgs args)
    {
        if (!busy && CurrentGroup is { } name && grouping?.Remove(name, Detail.SelectedItems.OfType<Keysound>().Select(sound => sound.Id)) == true)
            Refresh(name);
    }

    private async Task<string?> AskName(string title, string initial = "")
    {
        var input = new TextBox { Header = labels["GroupName"], Text = initial };
        var dialog = Dialog(title, input);
        dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(initial);
        input.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(input.Text);
        dialog.Opened += (_, _) => { input.Focus(FocusState.Programmatic); input.SelectAll(); };
        return await dialog.ShowAsync() == ContentDialogResult.Primary ? input.Text.Trim() : null;
    }

    private ContentDialog Dialog(string title, Control content) => new()
    {
        XamlRoot = Root.XamlRoot,
        Title = labels[title],
        Content = content,
        PrimaryButtonText = labels["Confirm"],
        CloseButtonText = labels["Cancel"],
        DefaultButton = ContentDialogButton.Primary
    };

    private MenuFlyoutItem Command(string key, Func<Task> action)
    {
        var item = new MenuFlyoutItem { Text = labels[key] };
        item.Click += async (_, _) =>
        {
            try { await action(); }
            catch (Exception error) { Show(labels["Error"], error.Message, InfoBarSeverity.Error); }
        };
        return item;
    }

    private async void OnImport(object sender, RoutedEventArgs args)
    {
        if (grouping is null)
            return;
        await RunAsync(async () =>
        {
            var picker = new FileOpenPicker();
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add(".json");
            if (await picker.PickSingleFileAsync() is not { } file)
                return;
            await Task.Run(() => grouping.Import(file.Path));
            Refresh();
            Show(labels.Format("Imported", grouping.Groups.Count), file.Path, InfoBarSeverity.Success);
        });
    }

    private async void OnExportGroups(object sender, RoutedEventArgs args)
    {
        if (grouping is null)
            return;
        await RunAsync(async () =>
        {
            if (await SavePathAsync("JSON", ".json", grouping.Chart.Name + "_groups") is not { } path)
                return;
            await Task.Run(() => grouping.Export(path));
            Show(labels["Saved"], path, InfoBarSeverity.Success);
        });
    }

    private async void OnExport(object sender, RoutedEventArgs args)
    {
        if (grouping is null || sender is not MenuFlyoutItem { Tag: string format })
            return;
        var includeMidi = IncludeMidi.IsEnabled && IncludeMidi.IsChecked == true;
        await RunAsync(async () =>
        {
            if (format == "bms")
            {
                var written = await Task.Run(() => BmsExports.WriteBms(grouping));
                Show(labels["Saved"], labels.Format("SavedBms", written.Count, grouping.Chart.Directory), InfoBarSeverity.Success);
                return;
            }

            if (await SavePathAsync(format.ToUpperInvariant(), "." + format, grouping.Chart.Name) is not { } path)
                return;
            var result = await Task.Run(() => format switch
            {
                "rpp" => BmsExports.WriteRpp(grouping, path, includeMidi),
                "dawproject" => BmsExports.WriteDawProject(grouping, path),
                _ => BmsExports.WriteMidi(grouping, path)
            });
            var lines = new List<string> { result.Path };
            if (result.Tracks > 0)
                lines.Add(labels.Format("SavedMidi", result.Tracks, result.Notes));
            var skipped = result.Warnings?.Count ?? 0;
            if (skipped > 0)
                lines.Add(labels.Format("Skipped", skipped));
            Show(labels["Saved"], string.Join(" · ", lines), skipped > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
            ToolTipService.SetToolTip(Feedback, skipped > 0 ? string.Join("\n", result.Warnings!.Take(8)) : null);
        });
    }

    private async Task<string?> SavePathAsync(string description, string extension, string name)
    {
        var picker = new FileSavePicker { SuggestedFileName = name, DefaultFileExtension = extension };
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.FileTypeChoices.Add(description, new[] { extension });
        return (await picker.PickSaveFileAsync())?.Path;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy)
            return;
        busy = true;
        UpdateControls();
        try { await action(); }
        catch (Exception error) { Show(labels["Error"], error.Message, InfoBarSeverity.Error); }
        finally
        {
            busy = false;
            UpdateControls();
        }
    }

    private void Show(string title, string message, InfoBarSeverity severity)
    {
        ToolTipService.SetToolTip(Feedback, null);
        Feedback.Title = title;
        Feedback.Message = message;
        Feedback.Severity = severity;
        Feedback.Visibility = Visibility.Visible;
        Feedback.IsOpen = true;
    }

    private void OnFeedbackClosed(InfoBar sender, InfoBarClosedEventArgs args) => sender.Visibility = Visibility.Collapsed;

    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, Action action, Func<bool>? canRun = null)
    {
        var shortcut = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        shortcut.Invoked += (_, args) =>
        {
            if (busy || canRun?.Invoke() == false)
                return;
            action();
            args.Handled = true;
        };
        Root.KeyboardAccelerators.Add(shortcut);
    }

    private bool FocusInside(UIElement target)
    {
        for (var element = FocusManager.GetFocusedElement(Root.XamlRoot) as DependencyObject; element is not null;
            element = VisualTreeHelper.GetParent(element))
        {
            if (ReferenceEquals(element, target))
                return true;
        }
        return false;
    }

    private static T? Ancestor<T>(object source) where T : DependencyObject
    {
        for (var element = source as DependencyObject; element is not null; element = VisualTreeHelper.GetParent(element))
        {
            if (element is T match)
                return match;
        }
        return null;
    }
}

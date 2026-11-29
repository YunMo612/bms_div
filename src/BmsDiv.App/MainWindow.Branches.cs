using BmsDiv.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace BmsDiv.App;

public sealed partial class MainWindow
{
    private ChartVariantSet? chartVariants;

    private async void OnSwitchVariants(object sender, RoutedEventArgs args)
    {
        if (grouping is not null && chartVariants is not null)
            await LoadAsync(grouping.Chart.Path, switchVariant: true);
    }

    private async Task<BmsChart?> ParseChartAsync(ChartVariantSet variants, string path, BmsChart? current)
    {
        var source = await Task.Run(() => variants.Read(path));
        if (!source.HasBranches && variants.Variants.Count == 1)
            return current ?? await Task.Run(() => source.Parse());

        var fields = new List<(BmsRandomBlock Block, ComboBox Picker, IReadOnlyList<int> Choices)>();
        var content = new StackPanel { Spacing = 10 };
        var difficulty = new ComboBox
        {
            Header = labels["ChartVariant"],
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Visibility = variants.Variants.Count > 1 ? Visibility.Visible : Visibility.Collapsed,
            ItemsSource = variants.Variants.Select(variant => variant.Display).ToArray(),
            SelectedIndex = Array.FindIndex(variants.Variants.ToArray(),
                variant => variant.Path.Equals(path, StringComparison.OrdinalIgnoreCase))
        };
        content.Children.Add(difficulty);

        var mode = new ToggleSwitch
        {
            OnContent = labels["ResolveBranches"],
            OffContent = labels["KeepBranches"]
        };
        AutomationProperties.SetName(mode, labels["ChartBranches"]);
        content.Children.Add(mode);

        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        content.Children.Add(message);

        var rows = new StackPanel { Spacing = 6 };
        var branchList = new ScrollViewer { Content = rows, MaxHeight = 248 };
        content.Children.Add(branchList);
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = labels["ChartBranches"],
            Content = content,
            PrimaryButtonText = labels[current is null ? "Open" : "SwitchVariants"],
            CloseButtonText = labels["Cancel"],
            DefaultButton = ContentDialogButton.Primary
        };

        BmsChartSource? selected = source;
        BmsChart? Previous(BmsChartSource file) =>
            string.Equals(current?.Path, file.Path, StringComparison.OrdinalIgnoreCase) ? current : variants.LastSelection(file.Path);

        void UpdateMode()
        {
            var conditional = selected?.HasBranches == true;
            mode.Visibility = conditional ? Visibility.Visible : Visibility.Collapsed;
            branchList.Visibility = conditional && mode.IsOn && fields.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            message.Visibility = conditional ? Visibility.Visible : Visibility.Collapsed;
            message.Text = labels[!mode.IsOn ? "RawBranchesHelp" : fields.Count > 0 ? "BranchHelp" : "FixedBranchHelp"];
        }

        void SetSource(BmsChartSource file)
        {
            selected = file;
            var previous = Previous(file);
            var picks = previous?.BranchSelections.ToDictionary(selection => selection.Block.Index, selection => selection.Value);
            rows.Children.Clear();
            fields.Clear();
            foreach (var block in file.RandomBlocks)
            {
                var title = labels.Format("RandomBlock", block.Index, block.Line, block.Maximum);
                var value = picks?.GetValueOrDefault(block.Index) ?? 0;
                var options = file.BranchChoices(block, value);
                var picker = new ComboBox
                {
                    MinWidth = 100,
                    ItemsSource = options.Select(option => option.ToString()).Prepend(labels["RandomValue"]).ToArray(),
                    SelectedIndex = value > 0 ? Array.IndexOf(options.ToArray(), value) + 1 : 0
                };
                AutomationProperties.SetName(picker, title);
                fields.Add((block, picker, options));
                var row = new Grid { ColumnSpacing = 10 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
                Grid.SetColumn(picker, 1);
                row.Children.Add(picker);
                rows.Children.Add(row);
            }
            mode.IsOn = previous?.BranchesResolved ?? file.HasBranches;
            UpdateMode();
            dialog.IsPrimaryButtonEnabled = true;
        }

        var request = 0;
        mode.Toggled += (_, _) => UpdateMode();
        difficulty.SelectionChanged += async (_, _) =>
        {
            if (difficulty.SelectedIndex < 0)
                return;
            var next = variants.Variants[difficulty.SelectedIndex].Path;
            if (string.Equals(selected?.Path, next, StringComparison.OrdinalIgnoreCase))
                return;

            var version = ++request;
            selected = null;
            dialog.IsPrimaryButtonEnabled = false;
            UpdateMode();
            message.Text = labels["Loading"];
            message.Visibility = Visibility.Visible;
            try
            {
                var file = await Task.Run(() => variants.Read(next));
                if (version == request)
                    SetSource(file);
            }
            catch (Exception error)
            {
                if (version == request)
                    message.Text = error.Message;
            }
        };

        SetSource(source);
        var outcome = await dialog.ShowAsync();
        request++;
        if (outcome != ContentDialogResult.Primary || selected is null)
            return null;

        var resolve = mode.IsOn;
        var choices = resolve ? fields.Where(field => field.Picker.SelectedIndex > 0)
            .ToDictionary(field => field.Block.Index, field => field.Choices[field.Picker.SelectedIndex - 1]) : null;
        if (Previous(selected) is { } cached && cached.BranchesResolved == resolve &&
            (!resolve || cached.BranchSelections.All(selection =>
                choices!.TryGetValue(selection.Block.Index, out var chosen) && chosen == selection.Value)))
            return cached;
        return await Task.Run(() => selected.Parse(resolve, choices));
    }

    private void UpdateBranchSummary(BmsChart? chart)
    {
        SwitchVariants.Content = labels["SwitchVariants"];
        var canSwitch = chart is not null && (chart.HasBranches || chartVariants?.Variants.Count > 1);
        SwitchVariants.Visibility = canSwitch ? Visibility.Visible : Visibility.Collapsed;
        SwitchVariants.IsEnabled = canSwitch && !busy;

        if (chart?.HasBranches != true)
        {
            ToolTipService.SetToolTip(ChartSummary, null);
            return;
        }

        var mode = labels[chart.BranchesResolved ? "BranchesResolved" : "BranchesKept"];
        var last = chart.BranchSelections.LastOrDefault();
        ChartSummary.Text += last is null ? $" · {mode}" : $" · {mode} #{last.Block.Index}={last.Value}";
        ToolTipService.SetToolTip(ChartSummary, string.Join("\n", chart.BranchSelections.Select(selection =>
            $"{labels.Format("RandomBlock", selection.Block.Index, selection.Block.Line, selection.Block.Maximum)} → {selection.Value}")
            .Prepend(mode)));
    }
}

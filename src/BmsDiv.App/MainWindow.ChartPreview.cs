using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Media.Playback;

namespace BmsDiv.App;

public sealed partial class MainWindow
{
    private CancellationTokenSource? chartPreviewRequest;
    private ChartPreviewPlayer? chartPreview;
    private RenderedChart? preparedChart;

    private void UpdateChartPreviewControls()
    {
        var visible = chartPreviewRequest is not null || chartPreview is not null;
        PreviewChart.Content = labels["PreviewChart"];
        PreviewChart.IsEnabled = grouping?.Chart.Keysounds.Count > 0 && !busy && !visible;
        ChartPreviewBand.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        ChartPreviewTitle.Text = labels["PreviewChart"];
        ChartPreviewPreparing.Text = labels["PreparingChartPreview"];
        ChartPreviewLoading.Visibility = chartPreviewRequest is null ? Visibility.Collapsed : Visibility.Visible;
        ChartPreviewRing.IsActive = chartPreviewRequest is not null;
        ChartPlayer.Visibility = chartPreview is null ? Visibility.Collapsed : Visibility.Visible;
        ToolTipService.SetToolTip(CloseChartPreview, labels["CloseChartPreview"]);
        AutomationProperties.SetName(CloseChartPreview, labels["CloseChartPreview"]);
        AutomationProperties.SetName(ChartPlayer, labels["PreviewChart"]);
    }

    private async void OnPreviewChart(object sender, RoutedEventArgs args) => await PreviewChartAsync();

    private async Task PreviewChartAsync()
    {
        if (grouping is null || busy || chartPreviewRequest is not null || chartPreview is not null)
            return;

        preview.Stop();
        using var request = new CancellationTokenSource();
        chartPreviewRequest = request;
        UpdateChartPreviewControls();
        var chart = grouping.Chart;
        RenderedChart? rendered = null;
        try
        {
            if (preparedChart is null)
            {
                rendered = await Task.Run(() => ChartPreviewRenderer.Render(chart, request.Token), request.Token);
                request.Token.ThrowIfCancellationRequested();
                preparedChart = rendered;
                rendered = null;
            }
            var skipped = preparedChart.SkippedAudio;
            var playback = new ChartPreviewPlayer(preparedChart);
            chartPreview = playback;

            var player = playback.Player;
            player.MediaFailed += OnChartMediaFailed;
            player.PlaybackSession.PlaybackStateChanged += OnChartPlaybackStateChanged;
            ChartPlayer.SetMediaPlayer(player);
            ChartPlayer.Source = playback.Source;
            player.Play();
            if (skipped > 0)
                Show(labels["PreviewChart"], labels.Format("Skipped", skipped), InfoBarSeverity.Warning);
        }
        catch (Exception) when (request.IsCancellationRequested) { }
        catch (Exception error)
        {
            ResetChartPreview(discardAudio: true);
            Show(labels["PreviewError"], error.Message, InfoBarSeverity.Error);
        }
        finally
        {
            rendered?.Dispose();
            if (ReferenceEquals(chartPreviewRequest, request))
            {
                chartPreviewRequest = null;
                UpdateChartPreviewControls();
            }
        }
    }

    private void OnChartMediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
    {
        var message = args.ErrorMessage;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!ReferenceEquals(chartPreview?.Player, sender))
                return;
            ResetChartPreview(discardAudio: true);
            Show(labels["PreviewError"], message, InfoBarSeverity.Error);
        });
    }

    private void OnChartPlaybackStateChanged(MediaPlaybackSession sender, object args)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (chartPreview?.Player.PlaybackSession is { } session
                && ReferenceEquals(session, sender) && session.PlaybackState == MediaPlaybackState.Playing)
                preview.Stop();
        });
    }

    private void OnCloseChartPreview(object sender, RoutedEventArgs args)
    {
        ResetChartPreview();
        PreviewChart.Focus(FocusState.Programmatic);
    }

    private void PauseChartForKeysound()
    {
        if (chartPreviewRequest is not null)
            ResetChartPreview();
        else
            chartPreview?.Player.Pause();
    }

    private void ResetChartPreview(bool discardAudio = false)
    {
        chartPreviewRequest?.Cancel();
        chartPreviewRequest = null;
        if (chartPreview is { } playback)
        {
            chartPreview = null;
            playback.Player.MediaFailed -= OnChartMediaFailed;
            playback.Player.PlaybackSession.PlaybackStateChanged -= OnChartPlaybackStateChanged;
            if (playback.Player.PlaybackSession.CanPause)
                playback.Player.Pause();
            ChartPlayer.Source = null;
            ChartPlayer.SetMediaPlayer(null);
            playback.Dispose();
        }
        if (discardAudio)
        {
            preparedChart?.Dispose();
            preparedChart = null;
        }
        UpdateChartPreviewControls();
    }
}

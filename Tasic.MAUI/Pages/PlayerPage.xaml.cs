using Microsoft.Maui.Controls;
using Tasic.MAUI.Services;

namespace Tasic.MAUI.Pages;

public partial class PlayerPage : ContentPage
{
    private bool _isDragging = false;
    private bool _isPlaying = false;
    private bool _isAnimating = true;
    private IDispatcherTimer _timer;

    private PlaybackService PlaybackService { get; }
    
    public PlayerPage(PlaybackService playbackService)
    {
        InitializeComponent();
        PlaybackService = playbackService;
        BindingContext = this;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(100);
        _timer.Tick += OnTimerTick;
        _timer.Start();

        PlaybackService.PlaybackEnded += OnPlaybackEnded;

        UpdateUI();
    }


    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isAnimating = true;

        lblTitle.Opacity = 0;
        lblTitle.TranslationY = 20;
        lblAtrist.Opacity = 0;
        lblAtrist.TranslationY = 20;
        AlbumFrame.Scale = 0.8;
        AlbumFrame.Opacity = 0;
        AlbumGlow.Scale = 0.5;
        AlbumGlow.Opacity = 0;
        AlbumGlowOuter.Scale = 0.5;
        AlbumGlowOuter.Opacity = 0;

        PlayPauseButton.Opacity = 0;
        PlayPauseButton.Scale = 0.8;
        PreviousButton.Opacity = 0;
        NextButton.Opacity = 0;

        await Task.Delay(100);

        var albumAnimation = Task.WhenAll(
            AlbumFrame.ScaleToAsync(1.0, 500, Easing.SpringOut),
            AlbumFrame.FadeToAsync(1, 400, Easing.CubicOut)
        );

        var glowAnimation = Task.WhenAll(
            AlbumGlow.ScaleToAsync(1.1, 600, Easing.CubicOut),
            AlbumGlow.FadeToAsync(0.18, 600, Easing.CubicOut),
            AlbumGlowOuter.ScaleToAsync(1.2, 700, Easing.CubicOut),
            AlbumGlowOuter.FadeToAsync(0.08, 700, Easing.CubicOut)
        );

        await Task.Delay(150);

        var titleAnimation = Task.WhenAll(
            lblTitle.FadeToAsync(1, 400, Easing.CubicOut),
            lblTitle.TranslateToAsync(0, 0, 400, Easing.CubicOut)
        );

        await Task.Delay(50);

        var artistAnimation = Task.WhenAll(
            lblAtrist.FadeToAsync(1, 400, Easing.CubicOut),
            lblAtrist.TranslateToAsync(0, 0, 400, Easing.CubicOut)
        );

        await Task.Delay(100);

        await Task.WhenAll(
            PlayPauseButton.FadeToAsync(1, 300, Easing.CubicOut),
            PlayPauseButton.ScaleToAsync(1.0, 300, Easing.SpringOut),
            PreviousButton.FadeToAsync(1, 300, Easing.CubicOut),
            NextButton.FadeToAsync(1, 300, Easing.CubicOut)
        );

        PlayPauseButton.Opacity = 1;
        PlayPauseButton.Scale = 1;

        await Task.WhenAll(albumAnimation, glowAnimation, titleAnimation, artistAnimation);

        StartGlowPulse();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _isAnimating = false;

        PlaybackService.PlaybackEnded -= OnPlaybackEnded;
        _timer.Tick -= OnTimerTick;
    }


    private void OnTimerTick(object? sender, EventArgs e)
    {
        UpdateSlider();
        CheckPlaybackEnded();
    }

    private void CheckPlaybackEnded()
    {
        if (PlaybackService.Player != null && 
            !PlaybackService.Player.IsPlaying &&
            PlaybackService.Player.CurrentPosition >= PlaybackService.Player.Duration - 0.5 &&
            PlaybackService.Player.Duration > 0)
        {
            MainThread.BeginInvokeOnMainThread(async () => await PlayNextWithAnimation());
        }
    }

    private void OnPlaybackEnded(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(async () => await PlayNextWithAnimation());

    private void UpdateSlider()
    {
        if (PlaybackService.Player != null && !_isDragging)
        {
            MusicSlider.Value = PlaybackService.Player.CurrentPosition;
            UpdateProgressBar();
            UpdateTimeLabels();
            UpdatePlayPauseIcon();
        }
    }

    private void UpdateProgressBar()
    {
        if (PlaybackService.Player != null && PlaybackService.Player.Duration > 0)
        {
            var progress = PlaybackService.Player.CurrentPosition / PlaybackService.Player.Duration;
            var maxWidth = MusicSlider.Width > 0 ? MusicSlider.Width : 300;
            ProgressFill.WidthRequest = maxWidth * progress;
        }
    }

    private void UpdateTimeLabels()
    {
        if (PlaybackService.Player != null)
        {
            var current = TimeSpan.FromSeconds(PlaybackService.Player.CurrentPosition);
            var duration = TimeSpan.FromSeconds(PlaybackService.Player.Duration);
            
            lblCurrentTime.Text = $"{(int)current.TotalMinutes}:{current.Seconds:D2}";
            lblDuration.Text = $"{(int)duration.TotalMinutes}:{duration.Seconds:D2}";
        }
    }

    private void UpdateUI()
    {
        if (PlaybackService.Player != null)
        {
            MusicSlider.Maximum = PlaybackService.Player.Duration;
            MusicSlider.Value = 0;
        }

        ProgressFill.WidthRequest = 0;
        lblCurrentTime.Text = "0:00";
        if (PlaybackService.Player != null)
        {
            var duration = TimeSpan.FromSeconds(PlaybackService.Player.Duration);
            lblDuration.Text = $"{(int)duration.TotalMinutes}:{duration.Seconds:D2}";
        }

        albumImage.Source = PlaybackService.CurrentMusic?.AlbumArtUri;
        lblTitle.Text = PlaybackService.CurrentMusic?.Title ?? "No Track Loaded";
        lblAtrist.Text = PlaybackService.CurrentMusic?.Artist ?? string.Empty;
        
        UpdatePlayPauseIcon();
    }

    private void UpdatePlayPauseIcon()
    {
        _isPlaying = PlaybackService.Player?.IsPlaying ?? false;
        PlayPauseIcon.Source = _isPlaying ? "iconpause.png" : "iconplay.png";
    }

    private async void StartGlowPulse()
    {
        while (_isAnimating)
        {
            var innerPulse = Task.WhenAll(
                AlbumGlow.ScaleToAsync(1.15, 2000, Easing.SinInOut),
                AlbumGlow.FadeToAsync(0.25, 2000, Easing.SinInOut)
            );
            var outerPulse = AlbumGlowOuter.ScaleToAsync(1.25, 2200, Easing.SinInOut);
            
            await Task.WhenAll(innerPulse, outerPulse);
            
            if (!_isAnimating) break;
            
            var innerPulseBack = Task.WhenAll(
                AlbumGlow.ScaleToAsync(1.05, 2000, Easing.SinInOut),
                AlbumGlow.FadeToAsync(0.18, 2000, Easing.SinInOut)
            );
            var outerPulseBack = AlbumGlowOuter.ScaleToAsync(1.15, 2200, Easing.SinInOut);
            
            await Task.WhenAll(innerPulseBack, outerPulseBack);
        }
    }

    private async Task AnimatePlay()
    {
        await Task.WhenAll(
            AlbumFrame.ScaleToAsync(1.05, 150, Easing.CubicIn),
            AlbumGlow.FadeToAsync(0.35, 150, Easing.CubicIn),
            AlbumGlowOuter.FadeToAsync(0.15, 150, Easing.CubicIn)
        );
        await Task.WhenAll(
            AlbumFrame.ScaleToAsync(1.0, 200, Easing.CubicOut),
            AlbumGlow.FadeToAsync(0.18, 200, Easing.CubicOut),
            AlbumGlowOuter.FadeToAsync(0.08, 200, Easing.CubicOut)
        );
    }


    #region UI Events

    private async void OnBackClicked(object sender, EventArgs e)
    {
        if (sender is Border border)
        {
            await border.ScaleToAsync(0.9, 50, Easing.CubicOut);
            await border.ScaleToAsync(1.0, 100, Easing.SpringOut);
        }
        await Shell.Current.GoToAsync("..");
    }

    private async void OnPlayPauseClicked(object sender, EventArgs e)
    {
        await PlayPauseButton.ScaleToAsync(0.9, 50, Easing.CubicIn);

        if (PlaybackService.Player?.IsPlaying == true)
            PlaybackService.Player?.Pause();
        else
            PlaybackService.Player?.Play();


        UpdatePlayPauseIcon();

        await PlayPauseButton.ScaleToAsync(1.0, 150, Easing.SpringOut);

        await AnimatePlay();
    }

    private void OnPlayClicked(object sender, EventArgs e)
    {
        PlaybackService.Player?.Play();
        UpdatePlayPauseIcon();
        _ = AnimatePlay();
    }

    private void OnPauseClicked(object sender, EventArgs e)
    {
        PlaybackService.Player?.Pause();
        UpdatePlayPauseIcon();
        _ = AnimatePlay();
    }

    private void OnStopClicked(object sender, EventArgs e) => PlaybackService.Player?.Stop();

    private void OnSliderDragStarted(object sender, EventArgs e) => _isDragging = true;

    private void OnSliderDragCompleted(object sender, EventArgs e)
    {
        PlaybackService.Player?.Seek(MusicSlider.Value);
        _isDragging = false;
        UpdateProgressBar();
    }

    private async Task PlayNextWithAnimation()
    {
        var fadeOutTask = Task.WhenAll(
            AlbumFrame.FadeToAsync(0, 180, Easing.CubicOut),
            AlbumFrame.ScaleToAsync(0.92, 180, Easing.CubicOut),
            lblTitle.FadeToAsync(0, 150, Easing.CubicOut),
            lblAtrist.FadeToAsync(0, 150, Easing.CubicOut)
        );

        await fadeOutTask;

        PlaybackService.PlayNext();

        await Task.Delay(50);
        UpdateUI();

        AlbumFrame.Scale = 0.95;
        lblTitle.TranslationY = 8;
        lblAtrist.TranslationY = 8;

        await Task.WhenAll(
            AlbumFrame.FadeToAsync(1, 250, Easing.CubicOut),
            AlbumFrame.ScaleToAsync(1.0, 300, Easing.CubicOut),
            lblTitle.FadeToAsync(1, 220, Easing.CubicOut),
            lblTitle.TranslateToAsync(0, 0, 220, Easing.CubicOut),
            lblAtrist.FadeToAsync(1, 220, Easing.CubicOut),
            lblAtrist.TranslateToAsync(0, 0, 220, Easing.CubicOut)
        );
    }

    private async void OnNextClicked(object sender, EventArgs e)
    {
        await NextButton.ScaleToAsync(0.85, 50, Easing.CubicIn);
        await NextButton.ScaleToAsync(1.0, 150, Easing.SpringOut);

        await PlayNextWithAnimation();
    }

    private async void OnPreviousClicked(object sender, EventArgs e)
    {
        await PreviousButton.ScaleToAsync(0.85, 50, Easing.CubicIn);
        await PreviousButton.ScaleToAsync(1.0, 150, Easing.SpringOut);

        var fadeOutTask = Task.WhenAll(
            AlbumFrame.FadeToAsync(0, 180, Easing.CubicOut),
            AlbumFrame.ScaleToAsync(0.92, 180, Easing.CubicOut),
            lblTitle.FadeToAsync(0, 150, Easing.CubicOut),
            lblAtrist.FadeToAsync(0, 150, Easing.CubicOut)
        );

        await fadeOutTask;

        PlaybackService.PlayPrevious();

        await Task.Delay(50);
        UpdateUI();

        AlbumFrame.Scale = 0.95;
        lblTitle.TranslationY = 8;
        lblAtrist.TranslationY = 8;

        await Task.WhenAll(
            AlbumFrame.FadeToAsync(1, 250, Easing.CubicOut),
            AlbumFrame.ScaleToAsync(1.0, 300, Easing.CubicOut),
            lblTitle.FadeToAsync(1, 220, Easing.CubicOut),
            lblTitle.TranslateToAsync(0, 0, 220, Easing.CubicOut),
            lblAtrist.FadeToAsync(1, 220, Easing.CubicOut),
            lblAtrist.TranslateToAsync(0, 0, 220, Easing.CubicOut)
        );
    }

    #endregion
}

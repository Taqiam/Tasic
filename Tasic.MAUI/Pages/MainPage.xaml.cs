using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Tasic.MAUI.Models;
using Tasic.MAUI.Services;

namespace Tasic.MAUI.Pages;

public enum SortField
{
    None,
    Title,
    Artist,
    Album,
    Duration,
    Year,
    DateAdded
}

public partial class MainPage : ContentPage, INotifyPropertyChanged
{
    private MusicStorageService MusicStorage;
    public PlaybackService PlaybackService { get; }

    private List<MusicModel> _originalOrder = new();
    private List<MusicModel> _currentList = new();
    private SortField _currentSortField = SortField.None;
    private bool _sortAscending = true;
    private string _searchQuery = string.Empty;

    private ObservableCollection<MusicModel> _musicItems = new();
    public ObservableCollection<MusicModel> MusicItems
    {
        get => _musicItems;
        set
        {
            _musicItems = value;
            OnPropertyChanged();
        }
    }

    public ICommand SelectMusicCommand { get; }


    public MainPage(MusicStorageService musicStorage, PlaybackService playbackService)
    {
        InitializeComponent();
        MusicStorage = musicStorage;
        PlaybackService = playbackService;
        SelectMusicCommand = new Command<MusicModel>(async (music) => await OnMusicSelected(music));
        BindingContext = this;
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private async Task OnMusicSelected(MusicModel selected)
    {
        if (selected == null) return;

        var currentList = _currentList.Count > 0 ? _currentList : MusicStorage.Musics;
        var index = currentList.IndexOf(selected);
        PlaybackService.SetPlaylist(currentList);
        PlaybackService.Play(index);
        await Shell.Current.GoToAsync(nameof(PlayerPage));
    }

    #region Scroll Animation

    // Scroll animation constants
    private const double MinScale = 0.92;
    private const double MaxScale = 1.0;
    private const double MinOpacity = 0.85;
    private const double MaxOpacity = 1.0;
    private const double ItemHeight = 80;

    private void OnMusicListScrolled(object sender, ScrolledEventArgs e) => ApplyScrollTransforms(e.ScrollY);

    private void ApplyScrollTransforms(double scrollY)
    {
        if (MusicCollection.Children.Count == 0) return;

        var viewportHeight = MusicScrollView.Height;
        var viewportCenter = viewportHeight / 2;

        foreach (var child in MusicCollection.Children)
        {
            if (child is not Border card) continue;

            var cardY = card.Y - scrollY;
            var cardCenter = cardY + (ItemHeight / 2);

            var distanceFromCenter = Math.Abs(cardCenter - viewportCenter);
            var maxDistance = viewportHeight / 2;
            var normalizedDistance = Math.Min(distanceFromCenter / maxDistance, 1.0);

            var easedDistance = normalizedDistance * normalizedDistance;

            var scale = MaxScale - (easedDistance * (MaxScale - MinScale));
            var opacity = MaxOpacity - (easedDistance * (MaxOpacity - MinOpacity));

            card.Scale = scale;
            card.Opacity = opacity;
        }
    }

    private async Task ApplyInitialScrollTransforms()
    {
        await Task.Delay(50);

        if (MusicScrollView.Height > 0)
        {
            ApplyScrollTransforms(MusicScrollView.ScrollY);
        }
    }

    #endregion

    private async void OpenPlayerPage(object sender, EventArgs e)
    {
        await MiniPlayerBar.ScaleToAsync(0.98, 50, Easing.CubicIn);
        await MiniPlayerBar.ScaleToAsync(1.0, 100, Easing.CubicOut);
        await Shell.Current.GoToAsync(nameof(PlayerPage));
    }

    private async void OnTogglePlayBar(object sender, EventArgs e)
    {
        if (sender is Border border)
        {
            await border.ScaleToAsync(0.9, 50, Easing.CubicIn);
            await border.ScaleToAsync(1.0, 100, Easing.SpringOut);
        }
        PlaybackService.TogglePlay();
        UpdateMiniPlayerIcon();
    }

    private void UpdateMiniPlayerIcon()
    {
        var isPlaying = PlaybackService.Player?.IsPlaying ?? false;
        MiniPlayerPlayIcon.Source = isPlaying ? "iconpause.png" : "iconplay.png";
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        if (MusicStorage.IsLoading) return;

        if (sender is Border border)
        {
            _ = AnimateRefreshButton(border);
        }

        await ForceReloadMusicsAsync();
    }

    private async Task AnimateRefreshButton(Border border)
    {
        while (MusicStorage.IsLoading)
        {
            await border.RotateToAsync(360, 600, Easing.Linear);
            border.Rotation = 0;
        }
    }

    private async Task LoadMusicsAsync()
    {
        ShowLoading(true);

        try
        {
            await MusicStorage.LoadMusicsAsync();
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                _originalOrder = [.. MusicStorage.Musics];
                _currentList = [.. MusicStorage.Musics];
                ApplyFiltersAndSort();
                UpdateNowPlayingState();
            });
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private async Task ForceReloadMusicsAsync()
    {
        ShowLoading(true);

        try
        {
            await MusicStorage.ForceReloadMusicsAsync();
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                _originalOrder = [.. MusicStorage.Musics];
                _currentList = [.. MusicStorage.Musics];
                ApplyFiltersAndSort();
                UpdateNowPlayingState();
            });
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private void ShowLoading(bool isLoading)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            LoadingOverlay.IsVisible = isLoading;
            MusicScrollView.IsVisible = !isLoading && MusicItems.Count > 0;
            EmptyStateContainer.IsVisible = !isLoading && MusicItems.Count == 0;
        });
    }

    private void UpdateNowPlayingState()
    {
        foreach (var music in _originalOrder)
        {
            music.IsPlaying = false;
        }

        var currentPath = PlaybackService.CurrentMusic?.Path;
        if (!string.IsNullOrEmpty(currentPath))
        {
            var playingTrack = _originalOrder.FirstOrDefault(m => m.Path == currentPath);
            if (playingTrack != null)
            {
                playingTrack.IsPlaying = true;
                PlaybackService.UpdateCurrentMusicReference(playingTrack);
            }
        }
    }

    private void UpdateTrackCount()
    {
        var count = MusicItems?.Count ?? 0;
        var totalCount = MusicStorage.Musics?.Count ?? 0;

        if (!string.IsNullOrEmpty(_searchQuery) && count != totalCount)
        {
            lblTrackCount.Text = $"{count} of {totalCount} tracks";
        }
        else
        {
            lblTrackCount.Text = $"{count} tracks";
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadMusicsAsync();

        UpdateMiniPlayerIcon();

        await ApplyEntranceAnimation();

        if (PlaybackService.HasMetadata && MiniPlayerBar.IsVisible)
        {
            MiniPlayerBar.TranslationY = 100;
            MiniPlayerBar.Opacity = 0;

            await Task.Delay(200);
            await Task.WhenAll(
                MiniPlayerBar.TranslateToAsync(0, 0, 300, Easing.CubicOut),
                MiniPlayerBar.FadeToAsync(1, 300, Easing.CubicOut)
            );
        }
    }

    private async Task ApplyEntranceAnimation()
    {
        await Task.Delay(100);

        int index = 0;
        foreach (var child in MusicCollection.Children)
        {
            if (child is Border card)
            {
                card.Scale = 0.7;
                card.Opacity = 0;
                card.TranslationY = 30;
            }
            index++;
        }

        index = 0;
        var animationTasks = new List<Task>();
        foreach (var child in MusicCollection.Children)
        {
            if (child is Border card)
            {
                var delay = index * 30;
                var cardIndex = index;

                animationTasks.Add(Task.Run(async () =>
                {
                    await Task.Delay(delay);
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await Task.WhenAll(
                            card.TranslateToAsync(0, 0, 300, Easing.CubicOut),
                            card.FadeToAsync(1, 250, Easing.CubicOut),
                            card.ScaleToAsync(1, 350, Easing.SpringOut)
                            );

                    });
                }));
            }
            index++;

            if (index > 10) break;
        }

        await Task.WhenAll(animationTasks);

        await ApplyInitialScrollTransforms();
    }

    #region Search Logic

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchQuery = e.NewTextValue ?? string.Empty;
        SearchClearButton.IsVisible = !string.IsNullOrEmpty(_searchQuery);

        ApplyFiltersAndSort();
    }

    private void OnSearchCompleted(object sender, EventArgs e) => SearchEntry.Unfocus();

    private async void OnSearchClear(object sender, EventArgs e)
    {
        if (sender is Border border)
        {
            await border.ScaleToAsync(0.8, 50, Easing.CubicIn);
            await border.ScaleToAsync(1.0, 100, Easing.SpringOut);
        }

        SearchEntry.Text = string.Empty;
        _searchQuery = string.Empty;
        SearchClearButton.IsVisible = false;
        ApplyFiltersAndSort();
    }

    private List<MusicModel> FilterBySearch(List<MusicModel> musics)
    {
        if (string.IsNullOrWhiteSpace(_searchQuery))
            return musics;

        var query = _searchQuery.ToLowerInvariant().Trim();

        return [.. musics.Where(m =>
            (m.Title?.ToLowerInvariant().Contains(query) ?? false) ||
            (m.Artist?.ToLowerInvariant().Contains(query) ?? false) ||
            (m.Album?.ToLowerInvariant().Contains(query) ?? false)
        )];
    }

    private void UpdateEmptyState()
    {
        if (!string.IsNullOrEmpty(_searchQuery))
        {
            EmptyStateIcon.Text = "🔍";
            EmptyStateTitle.Text = "No results found";
            EmptyStateSubtitle.Text = $"No tracks match \"{_searchQuery}\"";
        }
        else
        {
            EmptyStateIcon.Text = "🎵";
            EmptyStateTitle.Text = "No tracks yet";
            EmptyStateSubtitle.Text = "Your music library is empty";
        }
    }

    #endregion

    #region Sorting Logic

    private async void OnSortByTitle(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ApplySort(SortField.Title);
    }

    private async void OnSortByArtist(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ApplySort(SortField.Artist);
    }

    private async void OnSortByAlbum(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ApplySort(SortField.Album);
    }

    private async void OnSortByDuration(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ApplySort(SortField.Duration);
    }

    private async void OnSortByYear(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ApplySort(SortField.Year);
    }

    private async void OnSortByDateAdded(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ApplySort(SortField.DateAdded);
    }

    private async void OnSortReset(object sender, EventArgs e)
    {
        await AnimateSortButton(sender);
        ResetSort();
    }

    private async Task AnimateSortButton(object sender)
    {
        if (sender is Border border)
        {
            await border.ScaleToAsync(0.9, 50, Easing.CubicIn);
            await border.ScaleToAsync(1.0, 100, Easing.SpringOut);
        }
    }

    private void ApplySort(SortField field)
    {
        if (_currentSortField == field)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _currentSortField = field;
            _sortAscending = true;
        }

        UpdateSortButtonStates();
        SortResetButton.IsVisible = true;
        ApplyFiltersAndSort();
    }

    private void ResetSort()
    {
        _currentSortField = SortField.None;
        _sortAscending = true;

        UpdateSortButtonStates();
        SortResetButton.IsVisible = false;
        ApplyFiltersAndSort();
    }

    private void ApplyFiltersAndSort()
    {
        var result = new List<MusicModel>(_originalOrder.Count > 0 ? _originalOrder : MusicStorage.Musics);

        result = FilterBySearch(result);

        if (_currentSortField != SortField.None)
            result = SortMusics(result, _currentSortField, _sortAscending);


        _currentList = result;

        MusicItems.Clear();
        foreach (var music in result)
        {
            MusicItems.Add(music);
        }

        EmptyStateContainer.IsVisible = result.Count == 0;
        MusicScrollView.IsVisible = result.Count > 0;

        UpdateTrackCount();
        UpdateEmptyState();

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await Task.Delay(50);
            ApplyScrollTransforms(MusicScrollView.ScrollY);
        });
    }

    private List<MusicModel> SortMusics(List<MusicModel> musics, SortField field, bool ascending)
    {
        IEnumerable<MusicModel> sorted = field switch
        {
            SortField.Title => ascending
                ? musics.OrderBy(m => m.Title ?? "")
                : musics.OrderByDescending(m => m.Title ?? ""),
            SortField.Artist => ascending
                ? musics.OrderBy(m => m.Artist ?? "")
                : musics.OrderByDescending(m => m.Artist ?? ""),
            SortField.Album => ascending
                ? musics.OrderBy(m => m.Album ?? "")
                : musics.OrderByDescending(m => m.Album ?? ""),
            SortField.Duration => ascending
                ? musics.OrderBy(m => m.Duration)
                : musics.OrderByDescending(m => m.Duration),
            SortField.Year => ascending
                ? musics.OrderBy(m => m.Year)
                : musics.OrderByDescending(m => m.Year),
            SortField.DateAdded => ascending
                ? musics.OrderBy(m => m.Id)
                : musics.OrderByDescending(m => m.Id),
            _ => musics
        };

        return sorted.ToList();
    }

    private void UpdateSortButtonStates()
    {
        // Reset all arrows
        SortTitleArrow.Text = "";
        SortArtistArrow.Text = "";
        SortAlbumArrow.Text = "";
        SortDurationArrow.Text = "";
        SortYearArrow.Text = "";
        SortDateAddedArrow.Text = "";

        // Reset all button backgrounds
        SortTitleButton.BackgroundColor = Color.FromArgb("#222228");
        SortArtistButton.BackgroundColor = Color.FromArgb("#222228");
        SortAlbumButton.BackgroundColor = Color.FromArgb("#222228");
        SortDurationButton.BackgroundColor = Color.FromArgb("#222228");
        SortYearButton.BackgroundColor = Color.FromArgb("#222228");
        SortDateAddedButton.BackgroundColor = Color.FromArgb("#222228");

        var arrow = _sortAscending ? "↑" : "↓";
        var activeColor = Color.FromArgb("#2A2A32");

        switch (_currentSortField)
        {
            case SortField.Title:
                SortTitleArrow.Text = arrow;
                SortTitleButton.BackgroundColor = activeColor;
                break;
            case SortField.Artist:
                SortArtistArrow.Text = arrow;
                SortArtistButton.BackgroundColor = activeColor;
                break;
            case SortField.Album:
                SortAlbumArrow.Text = arrow;
                SortAlbumButton.BackgroundColor = activeColor;
                break;
            case SortField.Duration:
                SortDurationArrow.Text = arrow;
                SortDurationButton.BackgroundColor = activeColor;
                break;
            case SortField.Year:
                SortYearArrow.Text = arrow;
                SortYearButton.BackgroundColor = activeColor;
                break;
            case SortField.DateAdded:
                SortDateAddedArrow.Text = arrow;
                SortDateAddedButton.BackgroundColor = activeColor;
                break;
        }
    }

    #endregion
}

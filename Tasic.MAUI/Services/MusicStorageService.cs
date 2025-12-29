using CommunityToolkit.Maui.Alerts;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tasic.MAUI.Contrancts;
using Tasic.MAUI.Models;
using Tasic.MAUI.Tools;

namespace Tasic.MAUI.Services;

public class MusicStorageService : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private readonly IMusicService _musicService;

    public MusicStorageService(IMusicService musicService)
    {
        _musicService = musicService;
    }

    public List<MusicModel> Musics { get; set; } = new();

    private bool _isLoaded = false;
    public bool IsLoaded => _isLoaded;

    private bool _isLoading = false;
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (_isLoading != value)
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }
    }

    public async Task LoadMusicsAsync()
    {
        if (_isLoaded && Musics.Count > 0)
        {
            return;
        }

        await ForceReloadMusicsAsync();
    }

    public async Task ForceReloadMusicsAsync()
    {
        if (IsLoading) return;

        IsLoading = true;

        try
        {
            await PermissionHelper.CheckAndRequestMediaPermission();
            Musics = await Task.Run(() => _musicService.GetDeviceMusicAsync()).ConfigureAwait(false);
            _isLoaded = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void ClearCache()
    {
        _isLoaded = false;
        Musics.Clear();
    }
}

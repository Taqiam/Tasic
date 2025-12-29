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

    public async Task LoadMusics()
    {
        var permission = await PermissionHelper.CheckAndRequestMediaPermission();
        Musics = await _musicService.GetDeviceMusicAsync();
    }


}

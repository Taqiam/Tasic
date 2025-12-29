using Plugin.Maui.Audio;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tasic.MAUI.Models;

namespace Tasic.MAUI.Services;

public class PlaybackService : INotifyPropertyChanged
{
    private readonly IAudioManager _audioManager;
    private IAudioPlayer _player;
    private MusicModel _currentMusic;

    public event PropertyChangedEventHandler? PropertyChanged;
    
    public event EventHandler? PlaybackEnded;

    public MusicModel CurrentMusic
    {
        get => _currentMusic;
        private set
        {
            _currentMusic?.IsPlaying = false;            
            _currentMusic = value;
            _currentMusic?.IsPlaying = true;

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasMetadata));
        }
    }

    public bool HasMetadata => _currentMusic != null;

    private int currentMusicIndex = -1;
    private List<MusicModel> PlayList { get; set; } = new();
    public IAudioPlayer Player => _player;

    public PlaybackService(IAudioManager audioManager) => _audioManager = audioManager;

    public void SetPlaylist(List<MusicModel> playList)
    {
        PlayList = playList;
    }

    public void UpdateCurrentMusicReference(MusicModel newReference)
    {
        if (newReference != null && _currentMusic?.Path == newReference.Path)
        {
            _currentMusic = newReference;
            _currentMusic.IsPlaying = true;
            OnPropertyChanged(nameof(CurrentMusic));
        }
    }

    public void Play(int index)
    {
        if (PlayList == null || PlayList.Count == 0) return;
        
        if (index < 0 || index >= PlayList.Count)
        {
            index = 0;
        }
        currentMusicIndex = index;
        Play();
    }

    public void TogglePlay()
    {
        if (_player == null) return;

        if (_player.IsPlaying)
            _player.Pause();
        else
            _player.Play();
    }
  
    public void PlayNext()
    {
        if (PlayList == null || PlayList.Count == 0) return;
        
        var nextIndex = currentMusicIndex + 1;
        if (nextIndex >= PlayList.Count)
            nextIndex = 0;

        Play(nextIndex);
    }

    public void PlayPrevious()
    {
        if (PlayList == null || PlayList.Count == 0) return;
        
        var prevIndex = currentMusicIndex - 1;
        if (prevIndex < 0)
            prevIndex = PlayList.Count - 1;
        
        Play(prevIndex);
    }

    private void Play()
    {
        if (PlayList == null || PlayList.Count == 0) return;
        
        var music = PlayList[currentMusicIndex];
        if (CurrentMusic?.Path == music.Path && _player?.IsPlaying == true)
            return;

        if (_player != null)
            _player.PlaybackEnded -= OnPlayerPlaybackEnded;
        

        _player?.Stop();
        _player?.Dispose();

        CurrentMusic = music;

        var stream = File.OpenRead(music.Path);
        _player = _audioManager.CreatePlayer(stream);
        
        _player.PlaybackEnded += OnPlayerPlaybackEnded;
        
        _player.Play();
    }

    private void OnPlayerPlaybackEnded(object? sender, EventArgs e) => PlaybackEnded?.Invoke(this, EventArgs.Empty);

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

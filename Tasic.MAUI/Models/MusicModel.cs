using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Tasic.MAUI.Models;

public class MusicModel : INotifyPropertyChanged
{
    private bool _isPlaying;

    public long Id { get; set; }
    public string Title { get; set; }
    public string Artist { get; set; }
    public string Album { get; set; }
    public long AlbumId { get; set; }
    public string Path { get; set; }
    public long Duration { get; set; }
    public int Track { get; set; }
    public int Year { get; set; }
    public string AlbumArtUri { get; set; }

    /// <summary>
    /// Returns the duration formatted as mm:ss
    /// </summary>
    public string DurationFormatted
    {
        get
        {
            var timeSpan = TimeSpan.FromMilliseconds(Duration);
            return timeSpan.TotalHours >= 1
                ? $"{(int)timeSpan.TotalHours}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}"
                : $"{timeSpan.Minutes}:{timeSpan.Seconds:D2}";
        }
    }

    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (_isPlaying != value)
            {
                _isPlaying = value;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}


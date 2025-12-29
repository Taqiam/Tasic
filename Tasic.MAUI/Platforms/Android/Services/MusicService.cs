using Android.Content;
using Android.Provider;
using Tasic.MAUI.Contrancts;
using Tasic.MAUI.Models;

namespace Tasic.MAUI.Platforms.Android.Services;

public class MusicService : IMusicService
{
    public async Task<List<MusicModel>> GetDeviceMusicAsync()
    {
        var musicList = new List<MusicModel>();
        var context = Microsoft.Maui.ApplicationModel.Platform.AppContext;

        string[] projection =
        [
    MediaStore.Audio.Media.InterfaceConsts.Id,
    MediaStore.Audio.Media.InterfaceConsts.Title,
    MediaStore.Audio.Media.InterfaceConsts.Artist,
    MediaStore.Audio.Media.InterfaceConsts.Album,
    MediaStore.Audio.Media.InterfaceConsts.AlbumId,
    MediaStore.Audio.Media.InterfaceConsts.Data,
    MediaStore.Audio.Media.InterfaceConsts.Duration,
    MediaStore.Audio.Media.InterfaceConsts.Track,
    MediaStore.Audio.Media.InterfaceConsts.Year
];

        string selection = $"{MediaStore.Audio.Media.InterfaceConsts.IsMusic} != 0";

        using var cursor = context.ContentResolver.Query(
            MediaStore.Audio.Media.ExternalContentUri,
            projection,
            selection,
            null,
            null);

        if (cursor == null || !cursor.MoveToFirst())
            return musicList;

        int idCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Id);
        int titleCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Title);
        int artistCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Artist);
        int albumCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Album);
        int albumIdCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.AlbumId);
        int pathCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Data);
        int durationCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Duration);
        int trackCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Track);
        int yearCol = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Year);

        do
        {
            long albumId = cursor.GetLong(albumIdCol);

            var albumArtUri = global::Android.Net.Uri.Parse(
                $"content://media/external/audio/albumart/{albumId}");

            musicList.Add(new MusicModel
            {
                Id = cursor.GetLong(idCol),
                Title = cursor.GetString(titleCol),
                Artist = cursor.GetString(artistCol),
                Album = cursor.GetString(albumCol),
                AlbumId = albumId,
                Path = cursor.GetString(pathCol),
                Duration = cursor.GetLong(durationCol),
                Track = cursor.GetInt(trackCol),
                Year = cursor.GetInt(yearCol),
                AlbumArtUri = albumArtUri?.ToString()
            });

        } while (cursor.MoveToNext());

        return musicList;
    }

}
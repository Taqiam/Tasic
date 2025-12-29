using Tasic.MAUI.Models;

namespace Tasic.MAUI.Contrancts;

public interface IMusicService
{
    Task<List<MusicModel>> GetDeviceMusicAsync();
}
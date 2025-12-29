namespace Tasic.MAUI.Tools;

public static class PermissionHelper
{
    public static async Task<bool> CheckAndRequestMediaPermission()
    {
        var status = await Permissions.CheckStatusAsync<MusicPermission>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<MusicPermission>();

        return status == PermissionStatus.Granted;
    }
}



public class MusicPermission : Permissions.BasePlatformPermission
{
#if ANDROID
    public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
        OperatingSystem.IsAndroidVersionAtLeast(33)
        ? [("android.permission.READ_MEDIA_AUDIO", true)]
        : [("android.permission.READ_EXTERNAL_STORAGE", true)];
#endif
}
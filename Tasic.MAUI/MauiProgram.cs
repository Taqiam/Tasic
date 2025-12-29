using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Audio;
using Syncfusion.Maui.Toolkit.Hosting;
using System.Runtime.InteropServices;
using Tasic.MAUI.Contrancts;
using Tasic.MAUI.Pages;
using Tasic.MAUI.Services;

namespace Tasic.MAUI;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureSyncfusionToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        if ((OperatingSystem.IsAndroid() && OperatingSystem.IsAndroidVersionAtLeast(26))
            || (OperatingSystem.IsIOS() && OperatingSystem.IsIOSVersionAtLeast(15))
            || (OperatingSystem.IsMacCatalyst() && OperatingSystem.IsMacCatalystVersionAtLeast(15))
            || (RuntimeInformation.IsOSPlatform(OSPlatform.Create("Tizen")))
            || (OperatingSystem.IsWindows() && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)))
        {
            builder.UseMauiCommunityToolkitMediaElement();
        }

        builder.Services.AddSingleton<PlaybackService>();
        builder.Services.AddSingleton<MusicStorageService>();
        builder.Services.AddSingleton(AudioManager.Current);

        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<PlayerPage>();

#if ANDROID
        builder.Services.AddSingleton<IMusicService, Platforms.Android.Services.MusicService>();
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}

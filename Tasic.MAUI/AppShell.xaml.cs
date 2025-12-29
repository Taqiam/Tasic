using Tasic.MAUI.Pages;

namespace Tasic.MAUI;

public partial class AppShell : Shell
{
	public AppShell()
	{
        InitializeComponent();
        Routing.RegisterRoute(nameof(PlayerPage), typeof(PlayerPage));
	}
}

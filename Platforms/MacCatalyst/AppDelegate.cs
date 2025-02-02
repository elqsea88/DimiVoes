using Foundation;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace DimiVoestalpine.Platforms.MacCatalyst
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}

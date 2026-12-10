using Android.App;
using Android.Content.PM;
using Android.Views;
using Avalonia;
using Avalonia.Android;

namespace Epublisher.Android;

[Activity(
    Label = "Epublisher.App",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public class MainActivity : AvaloniaMainActivity
{
    public static Activity? CurrentActivity { get; private set; }

    protected override void OnResume()
    {
        base.OnResume();
        CurrentActivity = this;
    }

    protected override void OnDestroy()
    {
        if (CurrentActivity == this)
        {
            CurrentActivity = null;
        }
        base.OnDestroy();
    }
}

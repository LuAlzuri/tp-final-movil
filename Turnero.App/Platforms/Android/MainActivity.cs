using Android.App;
using Android.Content.PM;
using Android.Content;
using Android.OS;

namespace Turnero.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (!Reportes.DescargasPdfAndroid.RecibirResultado(requestCode, resultCode, data))
            base.OnActivityResult(requestCode, resultCode, data);
    }
}

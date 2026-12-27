using Android.App;
using Android.Content.PM;
using Android.OS;
using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette;

// Tablette : paysage (comme l'écran du PC) : le menu latéral et le tableau de bord gardent la même disposition.
// Téléphone : portrait, avec la disposition compacte. L'orientation est choisie dans OnCreate.
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        RequestedOrientation = Ecran.Selon(ScreenOrientation.SensorLandscape, ScreenOrientation.Portrait);
        base.OnCreate(savedInstanceState);
    }
}

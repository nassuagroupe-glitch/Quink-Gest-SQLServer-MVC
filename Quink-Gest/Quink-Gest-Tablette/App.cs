using System.Globalization;
using QuinkGest.Tablette.Pages;

namespace QuinkGest.Tablette;

public class App : Application
{
    public App()
    {
        // Mêmes formats que sur le PC : « 1 500 F », « 13/12/2026 ».
        var fr = new CultureInfo("fr-FR");
        CultureInfo.DefaultThreadCurrentCulture = fr;
        CultureInfo.DefaultThreadCurrentUICulture = fr;
        CultureInfo.CurrentCulture = fr;
        CultureInfo.CurrentUICulture = fr;
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new DemarragePage()) { Title = "QuinkGest" };

    /// <summary>Remplace l'écran affiché (connexion → application → connexion…).</summary>
    public static void Afficher(Page page)
    {
        var fenetre = Current?.Windows.FirstOrDefault();
        if (fenetre != null) fenetre.Page = page;
    }
}

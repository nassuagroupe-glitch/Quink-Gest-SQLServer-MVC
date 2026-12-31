using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace QuinkGest.Generateur;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("fr-FR");
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));
        try
        {
            // « --dossier <chemin> » : autre emplacement (essais). « --initialiser » : crée la clé sans ouvrir de fenêtre.
            var i = Array.IndexOf(e.Args, "--dossier");
            var coffre = CoffreCles.OuvrirOuCreer(i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : CoffreCles.DossierParDefaut);
            if (e.Args.Contains("--initialiser"))
            {
                Shutdown();
                return;
            }
            new MainWindow(coffre).Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Générateur de licences QuinkGest", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}

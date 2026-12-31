using QuinkGest.Controllers;
using QuinkGest.Models.Database;
using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Pages;

/// <summary>Écran de lancement : prépare la base (locale ou serveur du PC) puis ouvre la connexion.</summary>
public class DemarragePage : ContentPage
{
    private bool _lance;

    public DemarragePage()
    {
        BackgroundColor = Couleurs.Marine;
        Content = new ActivityIndicator
        {
            IsRunning = true, Color = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_lance) return;
        _lance = true;
        try
        {
            await Task.Run(Licence.LicenceAppareil.Demarrer);
            await ConfigurationServeur.Demarrer();
            // Base locale neuve : la première connexion crée le compte du gérant.
            var premiere = DatabaseHelper.EstLocale && await Task.Run(() => new ParametreController().ChargerTousLesUtilisateurs().Count == 0);
            App.Afficher(new ConnexionPage(premiere));
        }
        catch (Exception ex)
        {
            await Boites.Message("Erreur", $"Impossible d'ouvrir la base de données : {ex.GetBaseException().Message}");
        }
    }
}

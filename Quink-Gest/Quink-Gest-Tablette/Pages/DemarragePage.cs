using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Pages;

/// <summary>Écran de lancement : ouvre la connexion si le serveur est configuré, sinon sa configuration.</summary>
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
        App.Afficher(await ConfigurationServeur.Appliquer() ? new ConnexionPage() : new ConfigurationServeurPage());
    }
}

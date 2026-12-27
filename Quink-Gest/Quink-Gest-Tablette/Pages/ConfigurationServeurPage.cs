using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Pages;

/// <summary>
/// Paramètres de connexion à la base du PC (spécifique à la tablette) :
/// adresse IP du PC, port SQL Server et compte SQL de la tablette.
/// </summary>
public class ConfigurationServeurPage : ContentPage
{
    private readonly ChampTexte _champAdresse = new("Ex. 192.168.1.20");
    private readonly ChampTexte _champPort = new("14330", numerique: true);
    private readonly ChampTexte _champCompte = new("Compte SQL");
    private readonly ChampTexte _champMotDePasse = new("Mot de passe du compte", motDePasse: true);
    private readonly Button _boutonTester;
    private readonly Border _zoneMessage;
    private readonly Label _texteMessage = U.Texte("", 13, Couleurs.Danger);

    public ConfigurationServeurPage()
    {
        BackgroundColor = Couleurs.Surface;

        _champAdresse.Text = ConfigurationServeur.Adresse;
        _champPort.Text = ConfigurationServeur.Port;
        _champCompte.Text = ConfigurationServeur.Compte;
        _boutonTester = U.Bouton("Tester et enregistrer", async (_, _) => await TesterEtEnregistrer());
        _boutonTester.HeightRequest = Ecran.Selon(46, 42);

        _zoneMessage = new Border
        {
            BackgroundColor = Couleurs.DangerDoux, Stroke = Couleurs.DangerBordure, StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 }, Padding = new Thickness(12, 10),
            Margin = new Thickness(0, 18, 0, 0), IsVisible = false, Content = _texteMessage
        };

        var titre = U.TitrePage("Serveur de données");
        titre.FontSize = Ecran.Police(26);
        var sousTitre = U.SousTitrePage("L'application utilise la même base que le PC. Indiquez l'adresse du PC sur le réseau Wi-Fi.");
        sousTitre.Margin = new Thickness(0, 6, 0, Ecran.Selon(26, 16));

        var adressePort = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(110) },
            ColumnSpacing = 12, Margin = new Thickness(0, 0, 0, 16)
        };
        var rechercher = U.BoutonLien("Rechercher le PC", async (_, _) => await Rechercher());
        rechercher.Padding = new Thickness(0);
        rechercher.MinimumHeightRequest = 0;
        var libelleAdresse = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        libelleAdresse.Add(U.Libelle("Adresse IP du PC"), 0);
        libelleAdresse.Add(rechercher, 1);
        adressePort.Add(new VerticalStackLayout { Children = { libelleAdresse, _champAdresse } }, 0);
        adressePort.Add(new VerticalStackLayout { Children = { U.Libelle("Port"), _champPort } }, 1);
        _champCompte.Margin = new Thickness(0, 0, 0, 16);
        _champMotDePasse.Margin = new Thickness(0, 0, 0, 24);

        // Relance le démarrage normal : serveur déjà enregistré, sinon base locale.
        var annuler = U.BoutonLien("Annuler", (_, _) => App.Afficher(new DemarragePage()));
        annuler.HorizontalOptions = LayoutOptions.Center;
        annuler.Margin = new Thickness(0, 10, 0, 0);

        var formulaire = new VerticalStackLayout
        {
            Children =
            {
                titre, sousTitre, adressePort,
                U.Libelle("Compte SQL"), _champCompte,
                U.Libelle("Mot de passe"), _champMotDePasse,
                _boutonTester, _zoneMessage, annuler
            }
        };

        Content = ConnexionPage.Cadre(formulaire, 380);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Ecran.BarreEtat(fondSombre: false);
        if (string.IsNullOrEmpty(_champMotDePasse.Text))
            _champMotDePasse.Text = await ConfigurationServeur.MotDePasse() ?? "";
    }

    /// <summary>Cherche sur le Wi-Fi un appareil qui répond sur le port SQL Server et remplit l'adresse.</summary>
    private async Task Rechercher()
    {
        _zoneMessage.IsVisible = false;
        _champAdresse.Entree.Placeholder = "Recherche en cours…";
        var adresse = await ConfigurationServeur.RechercherPc(_champPort.Text);
        _champAdresse.Entree.Placeholder = "Ex. 192.168.1.20";
        if (adresse != null)
            _champAdresse.Text = adresse;
        else
            AfficherErreur("Aucun PC trouvé sur ce réseau Wi-Fi. Vérifiez que le PC est allumé, sur le même réseau, " +
                           "et que son pare-feu autorise le port SQL Server.");
    }

    private async Task TesterEtEnregistrer()
    {
        var adresse = _champAdresse.Text.Trim();
        var port = _champPort.Text.Trim();
        var compte = _champCompte.Text.Trim();
        var motDePasse = _champMotDePasse.Text;
        if (adresse.Length == 0 || compte.Length == 0 || motDePasse.Length == 0)
        {
            AfficherErreur("Renseignez l'adresse du PC, le compte et le mot de passe.");
            return;
        }

        _boutonTester.IsEnabled = false;
        _boutonTester.Text = "Connexion au PC…";
        _zoneMessage.IsVisible = false;
        try
        {
            ConfigurationServeur.Configurer(adresse, port, compte, motDePasse);
            await Task.Run(ConfigurationServeur.Tester);

            ConfigurationServeur.Adresse = adresse;
            ConfigurationServeur.Port = port;
            ConfigurationServeur.Compte = compte;
            await ConfigurationServeur.EnregistrerMotDePasse(motDePasse);
            App.Afficher(new ConnexionPage());
        }
        catch (Exception ex)
        {
            AfficherErreur($"Connexion impossible : {ex.GetBaseException().Message}");
        }
        finally
        {
            _boutonTester.IsEnabled = true;
            _boutonTester.Text = "Tester et enregistrer";
        }
    }

    private void AfficherErreur(string message)
    {
        _texteMessage.Text = message;
        _zoneMessage.IsVisible = true;
    }
}

using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Pages;

/// <summary>Connexion : même écran que LoginWindow du PC (panneau photo à gauche, formulaire à droite).</summary>
public class ConnexionPage : ContentPage
{
    private const string CleIdentifiants = "identifiants_connexion";

    private readonly AuthController _controller = new();
    private readonly ChampTexte _champNom = new("Saisissez votre identifiant");
    private readonly ChampTexte _champMotDePasse = new("Saisissez votre mot de passe", motDePasse: true);
    private readonly CheckBox _caseSouvenir = new() { Color = Couleurs.Primaire };
    private readonly Button _boutonConnexion;
    private readonly Border _zoneMessage;
    private readonly Label _texteMessage = U.Texte("", 13, Couleurs.Danger);
    private readonly Label _texteServeur = U.Texte("", 11, Couleurs.TexteDiscret);

    public ConnexionPage()
    {
        BackgroundColor = Couleurs.Surface;
        Shell.SetNavBarIsVisible(this, false);

        _boutonConnexion = U.Bouton("Se connecter", async (_, _) => await Connecter());
        _boutonConnexion.FontSize = 14;
        _boutonConnexion.HeightRequest = 46;
        _champMotDePasse.Entree.Completed += async (_, _) => await Connecter();
        _champNom.Entree.ReturnType = ReturnType.Next;
        _champNom.Entree.Completed += (_, _) => _champMotDePasse.Entree.Focus();

        _zoneMessage = new Border
        {
            BackgroundColor = Couleurs.DangerDoux, Stroke = Couleurs.DangerBordure, StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 }, Padding = new Thickness(12, 10),
            Margin = new Thickness(0, 18, 0, 0), IsVisible = false, Content = _texteMessage
        };

        var souvenir = new HorizontalStackLayout
        {
            Margin = new Thickness(-6, 0, 0, 22),
            Children = { _caseSouvenir, VCentre(U.Texte("Se souvenir de moi", 13)) }
        };
        var toucherSouvenir = new TapGestureRecognizer();
        toucherSouvenir.Tapped += (_, _) => _caseSouvenir.IsChecked = !_caseSouvenir.IsChecked;
        souvenir.GestureRecognizers.Add(toucherSouvenir);

        var titre = U.TitrePage("Connexion");
        titre.FontSize = 26;
        var sousTitre = U.SousTitrePage("Identifiez-vous pour accéder à votre espace de gestion.");
        sousTitre.Margin = new Thickness(0, 6, 0, 30);
        _champNom.Margin = new Thickness(0, 0, 0, 18);
        _champMotDePasse.Margin = new Thickness(0, 0, 0, 14);

        var formulaire = new VerticalStackLayout
        {
            WidthRequest = 360, VerticalOptions = LayoutOptions.Center,
            Children =
            {
                titre, sousTitre,
                U.Libelle("Nom d'utilisateur"), _champNom,
                U.Libelle("Mot de passe"), _champMotDePasse,
                souvenir, _boutonConnexion, _zoneMessage
            }
        };

        var serveur = _texteServeur;
        serveur.Text = $"Serveur : {ConfigurationServeur.Description}";
        serveur.VerticalOptions = LayoutOptions.Center;
        var lienServeur = U.BoutonLien("Modifier", (_, _) => App.Afficher(new ConfigurationServeurPage()));
        lienServeur.FontSize = 11;
        var pied = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.End, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 0, 0, 14),
            Children =
            {
                new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { serveur, lienServeur } },
                Centre(U.Texte("© QuinkGest — Gestion de quincaillerie", 11, Couleurs.TexteDiscret))
            }
        };

        var droite = new Grid();
        droite.Add(new ScrollView { Content = formulaire, VerticalOptions = LayoutOptions.Center });
        droite.Add(pied);

        var grille = new Grid { ColumnDefinitions = { new ColumnDefinition(420), new ColumnDefinition(GridLength.Star) } };
        grille.Add(PanneauMarque(), 0);
        grille.Add(droite, 1);
        Content = grille;

        _ = ChargerIdentifiants();
    }

    private static View VCentre(View v) { v.VerticalOptions = LayoutOptions.Center; return v; }
    private static View Centre(View v) { v.HorizontalOptions = LayoutOptions.Center; return v; }

    /// <summary>Panneau gauche : photo de la boutique, logo et slogan (identique au PC).</summary>
    public static View PanneauMarque()
    {
        var panneau = new Grid { IsClippedToBounds = true, BackgroundColor = Couleurs.Marine };
        panneau.Add(new Image { Source = "fond_connexion.png", Aspect = Aspect.AspectFill });
        panneau.Add(new BoxView
        {
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb("#E60F172A"), 0),
                new GradientStop(Color.FromArgb("#990F172A"), 0.45f),
                new GradientStop(Color.FromArgb("#F20F172A"), 1)
            }, new Point(0, 0), new Point(0, 1))
        });

        var logo = new Border
        {
            WidthRequest = 40, HeightRequest = 40, BackgroundColor = Couleurs.Primaire, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = new Label { Text = "Q", TextColor = Colors.White, FontSize = 22, FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var nom = U.Texte("QuinkGest", 20, Colors.White, true);
        nom.VerticalOptions = LayoutOptions.Center;
        var marque = new HorizontalStackLayout { Spacing = 12, VerticalOptions = LayoutOptions.Start, Children = { logo, nom } };

        var slogan = U.Texte("Votre quincaillerie, parfaitement maîtrisée.", 26, Colors.White, true);
        var texte = U.Texte("Ventes, stock, fournisseurs, crédits clients et caisse : toute votre activité au même endroit.",
            14, Color.FromArgb("#CBD5E1"));
        texte.Margin = new Thickness(0, 12, 0, 0);
        texte.LineHeight = 1.3;

        var contenu = new Grid { Padding = new Thickness(40, 40, 40, 36) };
        contenu.Add(marque);
        contenu.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.End, Children = { slogan, texte } });
        panneau.Add(contenu);
        return panneau;
    }

    private async Task ChargerIdentifiants()
    {
        var enregistres = await SecureStorage.Default.GetAsync(CleIdentifiants);
        if (enregistres?.Split('\n', 2) is [var nom, var motDePasse])
        {
            _champNom.Text = nom;
            _champMotDePasse.Text = motDePasse;
            _caseSouvenir.IsChecked = true;
        }
    }

    private async Task Connecter()
    {
        if (!_boutonConnexion.IsEnabled) return;
        _boutonConnexion.IsEnabled = false;
        _boutonConnexion.Text = "Connexion…";
        try
        {
            var nom = _champNom.Text;
            var motDePasse = _champMotDePasse.Text;
            (bool succes, string message, Utilisateur? utilisateur) resultat;
            try
            {
                resultat = await Task.Run(() => _controller.Connecter(nom, motDePasse));
            }
            catch (Exception ex)
            {
                // L'adresse du PC a peut-être changé (attribuée par la box) : on le recherche sur le Wi-Fi.
                _boutonConnexion.Text = "Recherche du PC…";
                if (!await ConfigurationServeur.RetrouverPc())
                {
                    AfficherErreur("Serveur injoignable : vérifiez que le PC est allumé et que la tablette est sur le même Wi-Fi.\n" +
                                   ex.GetBaseException().Message);
                    return;
                }
                _texteServeur.Text = $"Serveur : {ConfigurationServeur.Description}";
                try
                {
                    resultat = await Task.Run(() => _controller.Connecter(nom, motDePasse));
                }
                catch (Exception ex2)
                {
                    AfficherErreur($"Serveur injoignable : {ex2.GetBaseException().Message}");
                    return;
                }
            }

            if (!resultat.succes || resultat.utilisateur == null)
            {
                AfficherErreur(resultat.message);
                return;
            }

            if (_caseSouvenir.IsChecked)
                await SecureStorage.Default.SetAsync(CleIdentifiants, $"{nom}\n{motDePasse}");
            else
                SecureStorage.Default.Remove(CleIdentifiants);

            App.Afficher(new PrincipalPage(resultat.utilisateur));
        }
        finally
        {
            _boutonConnexion.IsEnabled = true;
            _boutonConnexion.Text = "Se connecter";
        }
    }

    private void AfficherErreur(string message)
    {
        _texteMessage.Text = message;
        _zoneMessage.IsVisible = true;
    }
}

using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Models.Database;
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

    // Première utilisation de la base locale : le formulaire crée le compte du gérant.
    private readonly bool _premiere;
    private readonly ChampTexte _champConfirmation = new("Saisissez-le une seconde fois", motDePasse: true);
    private string TexteBouton => _premiere ? "Créer mon compte" : "Se connecter";

    public ConnexionPage(bool premiereUtilisation = false)
    {
        _premiere = premiereUtilisation;
        BackgroundColor = Couleurs.Surface;
        Shell.SetNavBarIsVisible(this, false);

        _boutonConnexion = U.Bouton(TexteBouton, async (_, _) => await Connecter());
        _boutonConnexion.FontSize = 14;
        _boutonConnexion.HeightRequest = Ecran.Selon(46, 42);
        _champMotDePasse.Entree.Completed += async (_, _) =>
        {
            if (_premiere) _champConfirmation.Entree.Focus();
            else await Connecter();
        };
        _champConfirmation.Entree.Completed += async (_, _) => await Connecter();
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
            Margin = new Thickness(-6, 0, 0, Ecran.Selon(22, 10)),
            Children = { _caseSouvenir, VCentre(U.Texte("Se souvenir de moi", 13)) }
        };
        var toucherSouvenir = new TapGestureRecognizer();
        toucherSouvenir.Tapped += (_, _) => _caseSouvenir.IsChecked = !_caseSouvenir.IsChecked;
        souvenir.GestureRecognizers.Add(toucherSouvenir);

        var titre = U.TitrePage(_premiere ? "Bienvenue" : "Connexion");
        titre.FontSize = Ecran.Police(26);
        var sousTitre = U.SousTitrePage(_premiere
            ? "Première utilisation : choisissez votre nom d'utilisateur et votre mot de passe."
            : "Identifiez-vous pour accéder à votre espace de gestion.");
        sousTitre.Margin = new Thickness(0, 6, 0, Ecran.Selon(30, 18));
        _champNom.Margin = new Thickness(0, 0, 0, Ecran.Selon(18, 12));
        _champMotDePasse.Margin = new Thickness(0, 0, 0, Ecran.Selon(14, 6));

        var formulaire = new VerticalStackLayout
        {
            Children =
            {
                titre, sousTitre,
                U.Libelle("Nom d'utilisateur"), _champNom,
                U.Libelle("Mot de passe"), _champMotDePasse,
                souvenir, _boutonConnexion, _zoneMessage
            }
        };
        if (_premiere)
        {
            var libelle = U.Libelle("Confirmez le mot de passe");
            libelle.Margin = new Thickness(0, Ecran.Selon(4, 6), 0, 6);
            _champConfirmation.Margin = _champMotDePasse.Margin;
            var position = formulaire.Children.IndexOf(souvenir);
            formulaire.Children.Insert(position, libelle);
            formulaire.Children.Insert(position + 1, _champConfirmation);
        }

        var serveur = _texteServeur;
        serveur.Text = $"Serveur : {ConfigurationServeur.Description}";
        serveur.VerticalOptions = LayoutOptions.Center;
        var lienServeur = U.BoutonLien("Modifier", (_, _) => App.Afficher(new ConfigurationServeurPage()));
        lienServeur.FontSize = 11;
        var ligneServeur = new HorizontalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center, IsVisible = !DatabaseHelper.EstLocale, Children = { serveur, lienServeur }
        };
        var pied = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.End, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 0, 0, 14),
            Children =
            {
                ligneServeur,
                Centre(U.Texte("© QuinkGest — Gestion de quincaillerie", 11, Couleurs.TexteDiscret))
            }
        };

        Content = Cadre(formulaire, 360, pied);

        _ = ChargerIdentifiants();
    }

    private static View VCentre(View v) { v.VerticalOptions = LayoutOptions.Center; return v; }
    private static View Centre(View v) { v.HorizontalOptions = LayoutOptions.Center; return v; }

    /// <summary>Tablette : panneau photo à gauche ; téléphone : bandeau en haut, formulaire dessous sur toute la largeur.</summary>
    public static View Cadre(VerticalStackLayout formulaire, double largeur, View? pied = null)
    {
        if (Ecran.Telephone)
        {
            formulaire.Padding = new Thickness(24, 20, 24, 16);
            var marque = PanneauMarque();
            marque.HeightRequest = 290;
            var pile = new VerticalStackLayout { Children = { marque, formulaire } };
            if (pied != null) pile.Children.Add(pied);
            return new ScrollView { Content = pile };
        }

        formulaire.WidthRequest = largeur;
        formulaire.VerticalOptions = LayoutOptions.Center;
        var droite = new Grid();
        droite.Add(new ScrollView { Content = formulaire, VerticalOptions = LayoutOptions.Center });
        if (pied != null) droite.Add(pied);
        var grille = new Grid { ColumnDefinitions = { new ColumnDefinition(420), new ColumnDefinition(GridLength.Star) } };
        grille.Add(PanneauMarque(), 0);
        grille.Add(droite, 1);
        return grille;
    }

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

        var contenu = new Grid { Padding = Ecran.Selon(new Thickness(40, 40, 40, 36), new Thickness(24, 24, 24, 20)) };
        contenu.Add(marque);
        contenu.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.End, Children = { slogan, texte } });
        panneau.Add(contenu);
        return panneau;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Ecran.BarreEtat(fondSombre: false);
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
            if (_premiere && !await CreerCompte(nom, motDePasse)) return;
            (bool succes, string message, Utilisateur? utilisateur) resultat;
            try
            {
                resultat = await Task.Run(() => _controller.Connecter(nom, motDePasse));
            }
            catch (Exception ex)
            {
                if (DatabaseHelper.EstLocale)
                {
                    AfficherErreur($"Accès aux données impossible : {ex.GetBaseException().Message}");
                    return;
                }
                // L'adresse du PC a peut-être changé (attribuée par la box) : on le recherche sur le Wi-Fi.
                _boutonConnexion.Text = "Recherche du PC…";
                if (!await ConfigurationServeur.RetrouverPc())
                {
                    AfficherErreur("Serveur injoignable : vérifiez que le PC est allumé et que cet appareil est sur le même Wi-Fi.\n" +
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
            _boutonConnexion.Text = TexteBouton;
        }
    }

    /// <summary>Première utilisation : enregistre le compte gérant dans la base locale.</summary>
    private async Task<bool> CreerCompte(string nom, string motDePasse)
    {
        if (motDePasse != _champConfirmation.Text)
        {
            AfficherErreur("Les deux mots de passe sont différents.");
            return false;
        }
        try
        {
            var controleur = new ParametreController();
            var (succes, message) = await Task.Run(() =>
                // Compte déjà créé par un essai précédent : on passe directement à la connexion.
                controleur.ChargerTousLesUtilisateurs().Count > 0 ? (true, "") : 
                // Permis même si l'essai est terminé : sans compte, l'écran d'activation serait inaccessible.
                Models.Repository.VerrouLicence.SansVerrou(() => controleur.CreerUtilisateur(nom, motDePasse, nom, "gerant")));
            if (!succes) AfficherErreur(message);
            return succes;
        }
        catch (Exception ex)
        {
            AfficherErreur($"Création du compte impossible : {ex.GetBaseException().Message}");
            return false;
        }
    }

    private void AfficherErreur(string message)
    {
        _texteMessage.Text = message;
        _zoneMessage.IsVisible = true;
    }
}

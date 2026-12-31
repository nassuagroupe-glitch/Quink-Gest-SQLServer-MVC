using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Models.Database;
using QuinkGest.Tablette.Licence;
using QuinkGest.Tablette.Pages;
using QuinkGest.Tablette.Ui;
using static QuinkGest.Tablette.Vues.Module;

namespace QuinkGest.Tablette.Vues;

/// <summary>Paramètres : informations du commerce et comptes utilisateurs.</summary>
public class ParametresVue : ContentView
{
    private static readonly string[] Roles = { "vendeur", "gerant" };

    private readonly ParametreController _controller = new();
    private readonly Utilisateur _utilisateurConnecte;
    private Utilisateur? _utilisateurSelectionne;
    private string _logo = "";

    private readonly ChampTexte _nomCommerce = new("Nom du commerce", 200);
    private readonly ChampTexte _adresse = new("Adresse", 200);
    private readonly ChampTexte _telephone = new("Téléphone", 150);
    private readonly ChampTexte _devise = new("Devise", 80);
    private readonly ChampTexte _nomUtilisateur = new("Nom d'utilisateur", 160);
    private readonly ChampTexte _motDePasse = new("Mot de passe", 150);
    private readonly ChampTexte _nomComplet = new("Nom complet", 180);
    private readonly ChampListe _role = new("Rôle", 120);
    private readonly Button _supprimer;
    private readonly Tableau _grille;

    public ParametresVue(Utilisateur utilisateurConnecte)
    {
        _utilisateurConnecte = utilisateurConnecte;
        _role.Liste.ItemsSource = Roles;
        _role.Liste.SelectedIndex = 0;
        _supprimer = U.BoutonDanger("Supprimer", async (_, _) => await SupprimerUtilisateur());
        _supprimer.IsEnabled = false;

        _grille = new Tableau(new[]
        {
            Colonne.De<Utilisateur>("Nom d'utilisateur", GridLength.Star, u => u.NomUtilisateur, mobile: Mobile.Titre),
            Colonne.De<Utilisateur>("Nom complet", new GridLength(2, GridUnitType.Star), u => u.NomComplet),
            Colonne.De<Utilisateur>("Rôle", new GridLength(120), u => u.Role, mobile: Mobile.Valeur)
        }, selectionnable: true);
        var formulaire = new GroupeRepliable("Nouvel utilisateur", U.Rangee(_nomUtilisateur, _motDePasse, _nomComplet, _role,
            U.Bouton("Créer", async (_, _) => await CreerUtilisateur()), _supprimer));
        _grille.SelectionChangee += (_, o) =>
        {
            _utilisateurSelectionne = o as Utilisateur;
            if (_utilisateurSelectionne != null) formulaire.Ouvrir();
            _supprimer.IsEnabled = _utilisateurSelectionne != null;
        };

        var serveur = U.BoutonLien(
            DatabaseHelper.EstLocale ? "Données sur cet appareil · Relier au PC…" : "Données sur le PC · Serveur…",
            (_, _) => App.Afficher(new ConfigurationServeurPage()));
        serveur.HorizontalOptions = LayoutOptions.Center;
        var exemples = U.BoutonSecondaire("Charger 50 produits d'exemple", async (_, _) =>
        {
            if (await Boites.Confirmer("Ajouter 50 produits d'exemple au stock de cet appareil ?"))
                await Boites.Action(Donnees.ProduitsExemple.Charger);
        });
        exemples.IsVisible = DatabaseHelper.EstLocale; // jamais dans la base partagée du PC
        Content = Disposition(
            Fixe(Entete("Paramètres", "Informations du commerce et comptes utilisateurs.")),
            Fixe(new GroupeRepliable("Informations du commerce", U.Rangee(_nomCommerce, _adresse, _telephone, _devise,
                U.Bouton("Enregistrer", async (_, _) => await EnregistrerParametres())))),
            Fixe(formulaire),
            Remplit(_grille),
            Fixe(new VerticalStackLayout { Children = { exemples, serveur } }));
        _ = Charger();
    }

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_controller.ChargerParametres(), _controller.ChargerTousLesUtilisateurs()));
        if (donnees.Item1 == null) return;
        var p = donnees.Item1;
        ChampNomLicence(_nomCommerce, p.NomCommerce);
        _adresse.Text = p.Adresse;
        _telephone.Text = p.Telephone;
        _devise.Text = p.Devise;
        _logo = p.LogoChemin;
        _grille.Source = donnees.Item2;
    }

    /// <summary>Le nom d'un magasin licencié vient de sa licence : il est affiché sans pouvoir être modifié.</summary>
    internal static void ChampNomLicence(ChampTexte champ, string nom)
    {
        champ.Text = LicenceAppareil.NomImpose ?? nom;
        champ.IsEnabled = LicenceAppareil.NomImpose == null;
    }

    private async Task EnregistrerParametres()
    {
        var parametres = new Parametre
        {
            NomCommerce = _nomCommerce.Text, Adresse = _adresse.Text, Telephone = _telephone.Text, Devise = _devise.Text, LogoChemin = _logo
        };
        await Boites.Action(() => _controller.EnregistrerParametres(parametres));
    }

    private async Task CreerUtilisateur()
    {
        var (nom, mdp, complet, role) = (_nomUtilisateur.Text, _motDePasse.Text, _nomComplet.Text, _role.Selection as string ?? "vendeur");
        if (await Boites.Action(() => _controller.CreerUtilisateur(nom, mdp, complet, role)))
        {
            _nomUtilisateur.Clear();
            _motDePasse.Clear();
            _nomComplet.Clear();
            _role.Liste.SelectedIndex = 0;
            await Charger();
        }
    }

    private async Task SupprimerUtilisateur()
    {
        if (_utilisateurSelectionne == null) return;
        if (!await Boites.Confirmer($"Supprimer définitivement l'utilisateur « {_utilisateurSelectionne.NomUtilisateur} » ?")) return;
        var id = _utilisateurSelectionne.Id;
        if (await Boites.Action(() => _controller.SupprimerUtilisateur(id, _utilisateurConnecte.Id)))
        {
            _utilisateurSelectionne = null;
            _supprimer.IsEnabled = false;
            await Charger();
        }
    }
}

/// <summary>
/// Établissement : coordonnées imprimées sur les documents.
/// Le fichier du logo est stocké sur le PC : il se change depuis le PC.
/// </summary>
public class EtablissementVue : ContentView
{
    private readonly ParametreController _controller = new();
    private Parametre? _parametres;
    private readonly ChampTexte _nomCommerce = new("Nom du commerce");
    private readonly ChampTexte _adresse = new("Adresse");
    private readonly ChampTexte _telephone = new("Téléphone");

    public EtablissementVue()
    {
        _telephone.Entree.Keyboard = Keyboard.Telephone;
        var cadreLogo = new Border
        {
            WidthRequest = Ecran.Selon(104, 64), HeightRequest = Ecran.Selon(104, 64), BackgroundColor = Couleurs.SurfaceAlternee, Stroke = Couleurs.Bordure,
            StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new Label { Text = "Q", FontSize = Ecran.Selon(40, 26), TextColor = Couleurs.BordureForte, FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var texteLogo = U.Texte("Le logo est enregistré sur le PC : modifiez-le depuis l'application PC (Établissement › Parcourir…).",
            13, Couleurs.TexteSecondaire);
        texteLogo.VerticalOptions = LayoutOptions.Center;
        texteLogo.MaximumWidthRequest = 420;
        texteLogo.HorizontalOptions = LayoutOptions.Start;
        var logo = new Grid
        {
            ColumnSpacing = Ecran.Selon(20, 12),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        logo.Add(cadreLogo, 0);
        logo.Add(texteLogo, 1);

        _nomCommerce.Margin = new Thickness(0, 0, 0, 14);
        _adresse.Margin = new Thickness(0, 0, 0, 14);
        var enregistrer = U.Bouton("Enregistrer", async (_, _) => await Enregistrer());
        enregistrer.HorizontalOptions = Ecran.Selon(LayoutOptions.End, LayoutOptions.Fill);
        enregistrer.Margin = new Thickness(0, 16, 0, 0);
        var informations = new VerticalStackLayout
        {
            Margin = new Thickness(4),
            Children =
            {
                U.Libelle("Nom du commerce"), _nomCommerce,
                U.Libelle("Adresse"), _adresse,
                U.Libelle("Téléphone"), _telephone,
                enregistrer
            }
        };

        var titre = U.TitrePage("Établissement");
        titre.IsVisible = !Ecran.Telephone; // déjà dans la barre du haut
        var sousTitre = U.SousTitrePage("Logo et coordonnées imprimés sur vos documents.");
        sousTitre.Margin = new Thickness(0, 4, 0, 6);
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = Marges, Spacing = Ecran.Selon(14, 8),
                Children =
                {
                    new VerticalStackLayout { Children = { titre, sousTitre } },
                    U.Groupe("Logo de l'établissement", logo),
                    U.Groupe("Informations de l'établissement", informations)
                }
            }
        };
        _ = Charger();
    }

    private async Task Charger()
    {
        _parametres = await Boites.Base(_controller.ChargerParametres);
        if (_parametres == null) return;
        ParametresVue.ChampNomLicence(_nomCommerce, _parametres.NomCommerce);
        _adresse.Text = _parametres.Adresse;
        _telephone.Text = _parametres.Telephone;
    }

    private async Task Enregistrer()
    {
        if (_parametres == null) return;
        var parametres = new Parametre
        {
            NomCommerce = _nomCommerce.Text,
            Adresse = _adresse.Text,
            Telephone = _telephone.Text,
            Devise = _parametres.Devise,
            LogoChemin = _parametres.LogoChemin
        };
        if (await Boites.Action(() => _controller.EnregistrerParametres(parametres)))
            _parametres = parametres;
    }
}

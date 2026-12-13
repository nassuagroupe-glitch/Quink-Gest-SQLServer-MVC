using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Tablette.Ui;
using QuinkGest.Tablette.Vues;

namespace QuinkGest.Tablette.Pages;

/// <summary>
/// Écran principal : menu latéral (identique au PC) et zone de contenu
/// dans laquelle s'affichent le tableau de bord et les modules.
/// </summary>
public class PrincipalPage : ContentPage
{
    private readonly Utilisateur _utilisateur;
    private readonly ContentView _zoneContenu = new() { BackgroundColor = Couleurs.Fond };
    private readonly Dictionary<string, ElementMenu> _elements = new();
    private readonly Dictionary<string, Func<View>> _vues;
    private VenteVue? _vueVente; // conservée pour ne pas perdre le panier en changeant de module

    public PrincipalPage(Utilisateur utilisateur)
    {
        _utilisateur = utilisateur;
        BackgroundColor = Couleurs.Marine;

        _vues = new Dictionary<string, Func<View>>
        {
            ["TableauDeBord"] = CreerTableauDeBord,
            ["Vente"] = () => _vueVente ??= new VenteVue(_utilisateur),
            ["Produits"] = () => new ProduitsVue(),
            ["Clients"] = () => new ClientsVue(),
            ["Fournisseurs"] = () => new FournisseursVue(),
            ["Depenses"] = () => new DepensesVue(),
            ["Historique"] = () => new HistoriqueVentesVue(),
            ["RapportCaisse"] = () => new RapportCaisseVue(),
            ["Credits"] = () => new CreditsVue(),
            ["Relances"] = () => new RelancesVue(),
            ["Alertes"] = () => new AlertesStockVue(),
            ["Parametres"] = () => new ParametresVue(_utilisateur),
            ["Etablissement"] = () => new EtablissementVue()
        };

        var grille = new Grid { ColumnDefinitions = { new ColumnDefinition(248), new ColumnDefinition(GridLength.Star) } };
        grille.Add(CreerMenu(), 0);
        grille.Add(_zoneContenu, 1);
        Content = grille;

        Naviguer("TableauDeBord");
    }

    private View CreerMenu()
    {
        // Marque
        var logo = new Border
        {
            WidthRequest = 36, HeightRequest = 36, BackgroundColor = Couleurs.Primaire, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = new Label { Text = "Q", TextColor = Colors.White, FontSize = 19, FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var marque = new HorizontalStackLayout
        {
            Spacing = 12, Margin = new Thickness(24, 18, 20, 4),
            Children =
            {
                logo,
                new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    Children = { U.Texte("QuinkGest", 16, Colors.White, true), U.Texte("Gestion de quincaillerie", 11, Color.FromArgb("#94A3B8")) }
                }
            }
        };

        // Navigation
        var navigation = new VerticalStackLayout { Margin = new Thickness(0, 4, 0, 12) };
        void Section(string titre)
        {
            var l = U.Texte(titre, 11, Color.FromArgb("#64748B"), true);
            l.Margin = new Thickness(26, 12, 0, 4);
            navigation.Children.Add(l);
        }
        void Element(string cle, string libelle, string icone)
        {
            var e = new ElementMenu(libelle, icone);
            var toucher = new TapGestureRecognizer();
            toucher.Tapped += (_, _) => Naviguer(cle);
            e.GestureRecognizers.Add(toucher);
            _elements[cle] = e;
            navigation.Children.Add(e);
        }

        Section("PRINCIPAL");
        Element("TableauDeBord", "Tableau de bord", "icone_tableau_de_bord.png");
        Element("Vente", "Nouvelle vente", "icone_vente.png");
        Section("GESTION");
        Element("Produits", "Produits & stock", "icone_produits.png");
        Element("Clients", "Clients", "icone_clients.png");
        Element("Fournisseurs", "Fournisseurs", "icone_fournisseurs.png");
        Element("Depenses", "Dépenses", "icone_depenses.png");
        Section("SUIVI");
        Element("Historique", "Historique des ventes", "icone_historique.png");
        Element("RapportCaisse", "Rapport de caisse", "icone_rapport_caisse.png");
        Element("Credits", "Crédits en cours", "icone_credit.png");
        Element("Relances", "Relances", "icone_relances.png");
        Element("Alertes", "Alertes de stock", "icone_alertes.png");
        Section("ADMINISTRATION");
        Element("Parametres", "Paramètres", "icone_parametres.png");
        Element("Etablissement", "Établissement", "icone_etablissement.png");

        // Utilisateur + déconnexion
        var nom = string.IsNullOrWhiteSpace(_utilisateur.NomComplet) ? _utilisateur.NomUtilisateur : _utilisateur.NomComplet;
        var role = _utilisateur.Role switch { "gerant" => "Gérant", "vendeur" => "Vendeur", _ => _utilisateur.Role };
        var initiale = new Border
        {
            WidthRequest = 36, HeightRequest = 36, BackgroundColor = Color.FromArgb("#1E3A8A"), StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            Content = new Label { Text = string.IsNullOrEmpty(nom) ? "?" : nom[..1].ToUpperInvariant(), TextColor = Colors.White,
                FontSize = 14, FontFamily = U.PoliceGrasse, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var texteNom = U.Texte(nom, 13, Colors.White, true);
        texteNom.LineBreakMode = LineBreakMode.TailTruncation;
        // Sur une seule ligne (utilisateur + bouton de déconnexion) pour laisser la hauteur au menu.
        var deconnexion = U.BoutonBarre("⇥", (_, _) => App.Afficher(new ConnexionPage()));
        deconnexion.FontSize = 16;
        deconnexion.Padding = new Thickness(10, 4);
        deconnexion.VerticalOptions = LayoutOptions.Center;
        SemanticProperties.SetDescription(deconnexion, "Déconnexion");
        var identite = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { texteNom, U.Texte(role, 11, Color.FromArgb("#94A3B8")) } };
        var ligneUtilisateur = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        ligneUtilisateur.Add(initiale, 0);
        ligneUtilisateur.Add(identite, 1);
        ligneUtilisateur.Add(deconnexion, 2);
        var basMenu = new VerticalStackLayout
        {
            Padding = new Thickness(20, 10, 16, 12),
            Children = { new BoxView { Color = Color.FromArgb("#1E293B"), HeightRequest = 1, Margin = new Thickness(-20, -10, -16, 10) }, ligneUtilisateur }
        };

        var menu = new Grid
        {
            BackgroundColor = Couleurs.Marine,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        menu.Add(marque, 0, 0);
        menu.Add(new ScrollView { Content = navigation }, 0, 1);
        menu.Add(basMenu, 0, 2);
        return menu;
    }

    /// <summary>Ouvre un module (depuis le menu ou les raccourcis du tableau de bord).</summary>
    public void Naviguer(string cle)
    {
        if (!_vues.TryGetValue(cle, out var fabrique)) return;
        foreach (var (k, e) in _elements) e.Actif = k == cle;
        try
        {
            _zoneContenu.Content = fabrique();
        }
        catch (Exception ex)
        {
            _ = Boites.Message("Erreur", $"Impossible d'ouvrir ce module : {ex.Message}");
        }
    }

    private View CreerTableauDeBord()
    {
        var vue = new TableauDeBordVue(_utilisateur, Naviguer);
        vue.DonneesChargees += d =>
        {
            _elements["Alertes"].Pastille = d.NombreAlertes > 0 ? d.NombreAlertes.ToString() : "";
            _elements["Credits"].Pastille = d.NombreCredits > 0 ? d.NombreCredits.ToString() : "";
        };
        return vue;
    }

    /// <summary>Élément du menu : icône, libellé, pastille rouge optionnelle, état actif surligné.</summary>
    private sealed class ElementMenu : Grid
    {
        private readonly Border _fond;
        private readonly Label _texte;
        private readonly Border _pastille;
        private readonly Label _textePastille;
        private readonly BoxView _marque;

        public ElementMenu(string libelle, string icone)
        {
            Margin = new Thickness(12, 1);
            _texte = U.Texte(libelle, 13.5, Color.FromArgb("#CBD5E1"));
            _texte.VerticalOptions = LayoutOptions.Center;
            _texte.LineBreakMode = LineBreakMode.TailTruncation;

            _textePastille = new Label { TextColor = Colors.White, FontSize = 11, FontFamily = U.PoliceGrasse,
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            _pastille = new Border
            {
                BackgroundColor = Couleurs.Danger, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 9 },
                MinimumWidthRequest = 20, HeightRequest = 18, Padding = new Thickness(6, 0), VerticalOptions = LayoutOptions.Center,
                IsVisible = false, Content = _textePastille
            };

            var ligne = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 12
            };
            ligne.Add(new Image { Source = icone, WidthRequest = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center }, 0);
            ligne.Add(_texte, 1);
            ligne.Add(_pastille, 2);

            _fond = new Border
            {
                BackgroundColor = Colors.Transparent, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(12, 7), Content = ligne
            };
            _marque = new BoxView
            {
                Color = Couleurs.Primaire, WidthRequest = 3, HorizontalOptions = LayoutOptions.Start,
                Margin = new Thickness(-12, 8, 0, 8), CornerRadius = new CornerRadius(0, 2, 0, 2), IsVisible = false
            };
            Children.Add(_fond);
            Children.Add(_marque);
        }

        public bool Actif
        {
            set
            {
                _fond.BackgroundColor = value ? Color.FromArgb("#1E3A8A") : Colors.Transparent;
                _texte.TextColor = value ? Colors.White : Color.FromArgb("#CBD5E1");
                _texte.FontFamily = value ? U.PoliceGrasse : null;
                _marque.IsVisible = value;
            }
        }

        public string Pastille
        {
            set
            {
                _textePastille.Text = value;
                _pastille.IsVisible = !string.IsNullOrEmpty(value);
            }
        }
    }
}

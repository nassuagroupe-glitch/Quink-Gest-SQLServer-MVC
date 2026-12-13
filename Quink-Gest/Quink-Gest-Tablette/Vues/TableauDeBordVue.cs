using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Vues;

/// <summary>Tableau de bord : mêmes indicateurs et graphiques que sur le PC.</summary>
public class TableauDeBordVue : ContentView
{
    private static readonly Color TexteHausse = Color.FromArgb("#006C10");
    private static readonly Color TexteBaisse = Color.FromArgb("#B91C1C");

    private readonly TableauDeBordController _controller = new();
    private readonly Action<string> _naviguer;

    private readonly Label _texteVentesJour = U.KpiValeur();
    private readonly Label _texteDeltaJour = U.Texte("", 12, null, true);
    private readonly Label _texteNombreVentesJour = U.Texte("", 12, Couleurs.TexteDiscret);
    private readonly Label _texteVentesMois = U.KpiValeur();
    private readonly Label _texteDetailMois = U.KpiDetail();
    private readonly Label _texteCredits = U.KpiValeur();
    private readonly Label _texteDetailCredits = U.KpiDetail();
    private readonly Label _texteValeurStock = U.KpiValeur();
    private readonly Label _texteDetailStock = U.Texte("", 12, Couleurs.TexteDiscret);
    private readonly Label _iconeAlerteStock = U.Texte("▲", 11, Color.FromArgb("#DC3C3D"));
    private readonly Label _sousTitreVentes = U.KpiDetail();
    private readonly GraphiqueColonnes _graphiqueVentes = new() { HeightRequest = 250 };
    private readonly BarresHorizontales _barresModes = new();
    private readonly BarresHorizontales _barresProduits = new();
    private readonly BarresHorizontales _barresCredits = new();
    private readonly JaugesStock _jaugesStock = new();
    private readonly Tableau _dernieresVentes;

    public event Action<TableauDeBord>? DonneesChargees;

    public TableauDeBordVue(Utilisateur utilisateur, Action<string> naviguer)
    {
        _naviguer = naviguer;
        _iconeAlerteStock.IsVisible = false;

        var nom = string.IsNullOrWhiteSpace(utilisateur.NomComplet) ? utilisateur.NomUtilisateur : utilisateur.NomComplet;
        var date = DateTime.Now.ToString("dddd d MMMM yyyy", Format.Fr);
        date = char.ToUpper(date[0], Format.Fr) + date[1..];

        _dernieresVentes = new Tableau(new[]
        {
            Colonne.De<Vente>("Date", new GridLength(110), v => v.DateVente.ToString("dd/MM HH:mm", Format.Fr)),
            Colonne.De<Vente>("Client", GridLength.Star, v => v.ClientNom),
            Colonne.De<Vente>("Mode", new GridLength(120), v => v.ModePaiement),
            Colonne.De<Vente>("Montant", new GridLength(120), v => Format.Montant(v.MontantTotal), gras: true)
        }, messageVide: "Aucune vente sur les 30 derniers jours")
        { Stroke = Colors.Transparent, HeightRequest = 44 + 6 * 46 + 4 };

        var pile = new VerticalStackLayout { Padding = new Thickness(28, 24, 28, 32), Spacing = 18 };
        pile.Children.Add(Bandeau(date, $"Bonjour, {nom}"));
        pile.Children.Add(Indicateurs());
        pile.Children.Add(Rangee(2, 1,
            Section("Ventes des 14 derniers jours", _sousTitreVentes, _graphiqueVentes),
            Section("Modes de paiement", U.KpiDetail("Montant des ventes, 30 derniers jours"), _barresModes)));
        pile.Children.Add(Rangee(1, 1,
            Section("Produits les plus vendus", U.KpiDetail("Chiffre d'affaires par produit, 30 derniers jours"), _barresProduits),
            Section("Stock à surveiller", U.KpiDetail("Produits les plus proches de leur seuil d'alerte"), _jaugesStock,
                U.BoutonLien("Voir les alertes", (_, _) => _naviguer("Alertes")))));
        pile.Children.Add(Rangee(1, 2,
            Section("Crédits par ancienneté", U.KpiDetail("Reste à encaisser selon l'âge de la vente"), _barresCredits,
                U.BoutonLien("Relances", (_, _) => _naviguer("Relances"))),
            Section("Dernières ventes", U.KpiDetail("Les 6 ventes les plus récentes"), _dernieresVentes,
                U.BoutonLien("Historique", (_, _) => _naviguer("Historique")))));

        Content = new ScrollView { Content = pile };
        _ = Charger();
    }

    // ───────────── Construction ─────────────

    private View Bandeau(string date, string bienvenue)
    {
        var fond = new Grid { HeightRequest = 148 };
        fond.Add(new Image { Source = "fond_tableau_de_bord.jpg", Aspect = Aspect.AspectFill });
        fond.Add(new BoxView
        {
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb("#F20F172A"), 0),
                new GradientStop(Color.FromArgb("#B30F172A"), 0.55f),
                new GradientStop(Color.FromArgb("#590F172A"), 1)
            }, new Point(0, 0), new Point(1, 0))
        });

        var textes = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                U.Texte(date, 13, Color.FromArgb("#93C5FD"), true),
                Marge(U.Texte(bienvenue, 26, Colors.White, true), 0, 4),
                Marge(U.Texte("Voici l'activité de votre quincaillerie.", 13, Color.FromArgb("#CBD5E1")), 0, 4)
            }
        };
        var actualiser = U.BoutonBarre("⟳  Actualiser", async (_, _) => await Charger());
        var nouvelleVente = U.Bouton("+  Nouvelle vente", (_, _) => _naviguer("Vente"));
        var boutons = new HorizontalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center, Children = { actualiser, nouvelleVente } };

        var contenu = new Grid
        {
            Padding = new Thickness(28, 0),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        contenu.Add(textes, 0);
        contenu.Add(boutons, 1);
        fond.Add(contenu);

        return new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = fond };
    }

    private View Indicateurs()
    {
        var delta = new HorizontalStackLayout { Margin = new Thickness(0, 6, 0, 0), Children = { _texteDeltaJour, _texteNombreVentesJour } };
        var stock = new HorizontalStackLayout { Spacing = 5, Margin = new Thickness(0, 6, 0, 0), Children = { _iconeAlerteStock, _texteDetailStock } };
        _texteDetailMois.Margin = _texteDetailCredits.Margin = new Thickness(0, 6, 0, 0);

        var grille = new Grid { ColumnSpacing = 14 };
        for (var i = 0; i < 4; i++) grille.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grille.Add(CarteKpi("Ventes du jour", "↗", Couleurs.PrimaireDoux, Couleurs.Primaire, _texteVentesJour, delta, "Historique"), 0);
        grille.Add(CarteKpi("Ventes du mois", "▮", Couleurs.SuccesDoux, Couleurs.Succes, _texteVentesMois, _texteDetailMois, "RapportCaisse"), 1);
        grille.Add(CarteKpi("Crédits en cours", "▭", Couleurs.AvertissementDoux, Couleurs.Avertissement, _texteCredits, _texteDetailCredits, "Credits"), 2);
        grille.Add(CarteKpi("Valeur du stock", "◈", Color.FromArgb("#F5F3FF"), Color.FromArgb("#7C3AED"), _texteValeurStock, stock, "Produits"), 3);
        return grille;
    }

    private Border CarteKpi(string libelle, string symbole, Color fondIcone, Color couleurIcone, Label valeur, View detail, string module)
    {
        var icone = new Border
        {
            WidthRequest = 36, HeightRequest = 36, BackgroundColor = fondIcone, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 }, VerticalOptions = LayoutOptions.Start,
            Content = new Label { Text = symbole, TextColor = couleurIcone, FontSize = 16, FontFamily = U.PoliceGrasse,
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        var entete = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        entete.Add(U.KpiLibelle(libelle), 0);
        entete.Add(icone, 1);
        valeur.Margin = new Thickness(0, -6, 0, 0);

        var carte = U.Carte(new VerticalStackLayout { Children = { entete, valeur, detail } });
        var toucher = new TapGestureRecognizer();
        toucher.Tapped += (_, _) => _naviguer(module);
        carte.GestureRecognizers.Add(toucher);
        return carte;
    }

    private static Border Section(string titre, Label sousTitre, View contenu, Button? lien = null)
    {
        sousTitre.Margin = new Thickness(0, 2, 0, 0);
        var entete = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            Margin = new Thickness(0, 0, 0, 16)
        };
        entete.Add(new VerticalStackLayout { Children = { U.TitreSection(titre), sousTitre } }, 0);
        if (lien != null) entete.Add(lien, 1);
        return U.Carte(new VerticalStackLayout { Children = { entete, contenu } }, new Thickness(22, 18));
    }

    private static Grid Rangee(double gauche, double droite, View vueGauche, View vueDroite)
    {
        var g = new Grid
        {
            ColumnSpacing = 18,
            ColumnDefinitions = { new ColumnDefinition(new GridLength(gauche, GridUnitType.Star)), new ColumnDefinition(new GridLength(droite, GridUnitType.Star)) }
        };
        g.Add(vueGauche, 0);
        g.Add(vueDroite, 1);
        return g;
    }

    private static View Marge(View v, double gauche, double haut) { v.Margin = new Thickness(gauche, haut, 0, 0); return v; }

    // ───────────── Données ─────────────

    public async Task Charger()
    {
        var d = await Boites.Base(() => _controller.Charger());
        if (d == null) return;

        _texteVentesJour.Text = Format.Montant(Math.Round(d.VentesJour));
        if (d.VentesHier > 0)
        {
            var variation = (d.VentesJour - d.VentesHier) / d.VentesHier;
            var hausse = variation >= 0;
            _texteDeltaJour.TextColor = hausse ? TexteHausse : TexteBaisse;
            _texteDeltaJour.Text = $"{(hausse ? "▲ +" : "▼ −")}{Math.Abs(variation).ToString("0 %", Format.Fr).Replace(' ', ' ')} vs hier";
            _texteNombreVentesJour.Text = $" · {d.NombreVentesJour} vente(s)";
        }
        else
        {
            _texteDeltaJour.Text = "";
            _texteNombreVentesJour.Text = $"{d.NombreVentesJour} vente(s) aujourd'hui";
        }

        _texteVentesMois.Text = Format.Montant(Math.Round(d.VentesMois));
        _texteDetailMois.Text = $"{d.NombreVentesMois} vente(s) · dépenses {Format.Montant(Math.Round(d.DepensesMois))}";
        _texteCredits.Text = Format.Montant(Math.Round(d.CreditsEnCours));
        _texteDetailCredits.Text = d.NombreCredits == 0 ? "Aucun crédit en attente" : $"{d.NombreCredits} vente(s) non soldée(s)";
        _texteValeurStock.Text = Format.Montant(Math.Round(d.ValeurStock));
        _iconeAlerteStock.IsVisible = d.NombreAlertes > 0;
        _texteDetailStock.Text = d.NombreAlertes > 0
            ? $"{d.NombreAlertes} produit(s) en alerte sur {d.NombreProduits}"
            : $"{d.NombreProduits} produit(s), aucun en alerte";

        _sousTitreVentes.Text = $"Chiffre d'affaires quotidien · {Format.Montant(Math.Round(d.Ventes14Jours.Sum(p => p.Total)))} sur la période";
        _graphiqueVentes.Afficher(d.Ventes14Jours);
        _barresModes.Afficher(d.ModesPaiement30Jours, "Aucune vente sur 30 jours");
        _barresProduits.Afficher(d.MeilleuresVentes30Jours, "Aucune vente sur 30 jours");
        _barresCredits.Afficher(d.CreditsParAnciennete, "Aucun crédit en cours");
        _jaugesStock.Afficher(d.StockASurveiller);
        _dernieresVentes.Source = d.DernieresVentes;

        DonneesChargees?.Invoke(d);
    }
}

using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Tablette.Ui;
using static QuinkGest.Tablette.Vues.Module;

namespace QuinkGest.Tablette.Vues;

/// <summary>Historique des ventes du jour.</summary>
public class HistoriqueVentesVue : ContentView
{
    private readonly VenteController _controller = new();
    private readonly Label _total = U.KpiValeur();
    private readonly Label _detail = U.KpiDetail();
    private readonly Tableau _grille;

    public HistoriqueVentesVue()
    {
        _grille = new Tableau(new[]
        {
            Colonne.De<Vente>("Numéro", new GridLength(160), v => v.Numero),
            Colonne.De<Vente>("Client", GridLength.Star, v => v.ClientNom, mobile: Mobile.Titre),
            Colonne.De<Vente>("Montant", new GridLength(120), v => Format.Montant(v.MontantTotal), mobile: Mobile.Valeur),
            Colonne.De<Vente>("Mode", new GridLength(130), v => v.ModePaiement),
            Colonne.De<Vente>("Heure", new GridLength(80), v => v.DateVente.ToString("HH:mm", Format.Fr))
        }, messageVide: "Aucune vente aujourd'hui");

        Content = Disposition(
            Fixe(Entete("Historique des ventes", "Toutes les ventes enregistrées aujourd'hui.",
                U.CarteKpi("Total du jour", Couleurs.Succes, _total, _detail))),
            Remplit(_grille));
        _ = Charger();
    }

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_controller.HistoriqueDuJour(), _controller.TotalVenduAujourdhui()));
        if (donnees.Item1 == null) return;
        _grille.Source = donnees.Item1;
        _total.Text = Format.Montant(Math.Round(donnees.Item2));
        _detail.Text = $"{donnees.Item1.Count} vente(s) enregistrée(s)";
    }
}

/// <summary>Rapport de caisse : recettes, dépenses et solde net d'une journée.</summary>
public class RapportCaisseVue : ContentView
{
    private readonly VenteController _venteController = new();
    private readonly DepenseController _depenseController = new();
    private readonly DatePicker _date;
    private readonly Label _totalVentes = U.KpiValeur(), _detailVentes = U.KpiDetail();
    private readonly Label _totalDepenses = U.KpiValeur(), _detailDepenses = U.KpiDetail();
    private readonly Label _soldeNet = U.KpiValeur();
    private readonly Label _parMode = U.Texte("", 13);
    private readonly Tableau _grilleVentes, _grilleDepenses;

    public RapportCaisseVue()
    {
        _date = new DatePicker { Date = DateTime.Today, Format = "dd/MM/yyyy", FontSize = Ecran.Police(13), TextColor = Couleurs.Texte, VerticalOptions = LayoutOptions.Center };
        _date.DateSelected += async (_, _) => await Charger();
        var cadreDate = new Border
        {
            BackgroundColor = Couleurs.Surface, Stroke = Couleurs.BordureForte, StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 }, Padding = new Thickness(10, 0), HeightRequest = Ecran.Selon(42, 38), WidthRequest = Ecran.Selon(160, 130),
            Content = _date
        };
        var libelleDate = U.Libelle("Date");
        libelleDate.VerticalOptions = LayoutOptions.Center;
        libelleDate.Margin = new Thickness(0, 0, 4, 0);
        var selection = new HorizontalStackLayout
        {
            Spacing = 10, VerticalOptions = LayoutOptions.Center,
            Children = { libelleDate, cadreDate, U.BoutonSecondaire("Actualiser", async (_, _) => await Charger()) }
        };

        _soldeNet.TextColor = Colors.White;
        var indicateurs = new Grid { ColumnSpacing = Ecran.Selon(14, 8), RowSpacing = 8 };
        for (var i = 0; i < Ecran.Selon(3, 2); i++) indicateurs.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        indicateurs.Add(U.CarteKpi("Total des ventes", Couleurs.Succes, _totalVentes, _detailVentes), 0);
        indicateurs.Add(U.CarteKpi("Total des dépenses", Couleurs.Danger, _totalDepenses, _detailDepenses), 1);
        var detailSolde = U.KpiDetail("Ventes − dépenses");
        detailSolde.TextColor = Color.FromArgb("#64748B");
        var carteSolde = U.CarteKpi("Solde net de caisse", Couleurs.Primaire, _soldeNet, detailSolde, Couleurs.Marine, Color.FromArgb("#94A3B8"));
        if (Ecran.Telephone)
        {
            indicateurs.RowDefinitions = new RowDefinitionCollection { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) };
            indicateurs.Add(carteSolde, 0, 1);
            Grid.SetColumnSpan(carteSolde, 2);
        }
        else
            indicateurs.Add(carteSolde, 2);

        var libelleMode = U.KpiLibelle("Par mode de paiement");
        libelleMode.VerticalOptions = LayoutOptions.Center;
        _parMode.VerticalOptions = LayoutOptions.Center;
        var modes = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 18 };
        modes.Add(libelleMode, 0);
        modes.Add(_parMode, 1);

        _grilleVentes = new Tableau(new[]
        {
            Colonne.De<Vente>("Numéro", new GridLength(130), v => v.Numero),
            Colonne.De<Vente>("Client", GridLength.Star, v => v.ClientNom, mobile: Mobile.Titre),
            Colonne.De<Vente>("Montant", new GridLength(100), v => Format.Montant(v.MontantTotal), mobile: Mobile.Valeur),
            Colonne.De<Vente>("Mode", new GridLength(100), v => v.ModePaiement),
            Colonne.De<Vente>("Heure", new GridLength(70), v => v.DateVente.ToString("HH:mm", Format.Fr))
        }, messageVide: "Aucune vente");
        _grilleDepenses = new Tableau(new[]
        {
            Colonne.De<Depense>("Description", GridLength.Star, d => d.Description, mobile: Mobile.Titre),
            Colonne.De<Depense>("Catégorie", new GridLength(120), d => d.Categorie),
            Colonne.De<Depense>("Montant", new GridLength(100), d => Format.Montant(d.Montant), mobile: Mobile.Valeur)
        }, messageVide: "Aucune dépense");

        var details = new Grid { ColumnSpacing = 14, RowSpacing = 8 };
        for (var i = 0; i < 2; i++)
        {
            if (Ecran.Telephone) details.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            else details.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }
        details.Add(Colonnes("Ventes", _grilleVentes), 0, 0);
        details.Add(Colonnes("Dépenses", _grilleDepenses), Ecran.Selon(1, 0), Ecran.Selon(0, 1));

        Content = Disposition(
            Fixe(Entete("Rapport de caisse", "Recettes, dépenses et solde net pour la journée sélectionnée.", selection)),
            Fixe(indicateurs),
            Fixe(U.Carte(modes, Ecran.Selon(new Thickness(20, 12), new Thickness(12, 8)))),
            Remplit(details));
        _ = Charger();
    }

    private static Grid Colonnes(string titre, View tableau)
    {
        var g = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }, RowSpacing = Ecran.Selon(10, 5) };
        g.Add(U.TitreSection(titre), 0, 0);
        g.Add(tableau, 0, 1);
        return g;
    }

    private async Task Charger()
    {
        var debut = (_date.Date ?? DateTime.Today).Date;
        var fin = debut.AddDays(1).AddSeconds(-1);
        var donnees = await Boites.Base(() => (_venteController.HistoriquePeriode(debut, fin), _depenseController.HistoriquePeriode(debut, fin)));
        if (donnees.Item1 == null) return;
        var (ventes, depenses) = donnees;

        _grilleVentes.Source = ventes;
        _grilleDepenses.Source = depenses;
        var totalVentes = ventes.Sum(v => v.MontantTotal);
        var totalDepenses = depenses.Sum(d => d.Montant);
        _totalVentes.Text = Format.Montant(Math.Round(totalVentes));
        _detailVentes.Text = $"{ventes.Count} vente(s)";
        _totalDepenses.Text = Format.Montant(Math.Round(totalDepenses));
        _detailDepenses.Text = $"{depenses.Count} dépense(s)";
        _soldeNet.Text = Format.Montant(Math.Round(totalVentes - totalDepenses));

        var parMode = ventes.GroupBy(v => v.ModePaiement)
            .Select(g => $"{g.Key} : {Format.Montant(Math.Round(g.Sum(v => v.MontantTotal)))}").ToList();
        _parMode.Text = parMode.Count > 0 ? string.Join("   ·   ", parMode) : "Aucune vente pour cette date";
    }
}

/// <summary>Crédits en cours : enregistrement des paiements partiels ou totaux.</summary>
public class CreditsVue : ContentView
{
    private readonly VenteController _controller = new();
    private Vente? _venteSelectionnee;
    private readonly Label _total = U.KpiValeur(), _detail = U.KpiDetail();
    private readonly ChampTexte _montant = new("Montant payé", 160, numerique: true);
    private readonly Button _enregistrer;
    private readonly Tableau _grille;

    public CreditsVue()
    {
        _enregistrer = U.Bouton("Enregistrer le paiement", async (_, _) => await EnregistrerPaiement());
        _enregistrer.IsEnabled = false;
        _grille = new Tableau(new[]
        {
            Colonne.De<Vente>("Numéro", new GridLength(140), v => v.Numero),
            Colonne.De<Vente>("Client", GridLength.Star, v => v.ClientNom, mobile: Mobile.Titre),
            Colonne.De<Vente>("Date", new GridLength(110), v => v.DateVente.ToString("dd/MM/yyyy", Format.Fr)),
            Colonne.De<Vente>("Total", new GridLength(110), v => Format.Montant(v.MontantTotal), mobile: Mobile.DetailTitre),
            Colonne.De<Vente>("Payé", new GridLength(110), v => Format.Montant(v.MontantPaye), mobile: Mobile.DetailTitre),
            Colonne.De<Vente>("Solde", new GridLength(110), v => Format.Montant(v.Solde), gras: true, couleur: Couleurs.Avertissement, mobile: Mobile.Valeur)
        }, selectionnable: true, messageVide: "Aucun crédit en cours");
        _grille.SelectionChangee += (_, o) =>
        {
            _venteSelectionnee = o as Vente;
            _enregistrer.IsEnabled = _venteSelectionnee != null;
        };

        Content = Disposition(
            Fixe(Entete("Crédits en cours", "Sélectionnez une vente pour enregistrer un paiement partiel ou total.",
                U.CarteKpi("Total restant dû", Couleurs.Avertissement, _total, _detail))),
            Remplit(_grille),
            Fixe(U.Groupe("Enregistrer un paiement", U.Rangee(_montant, _enregistrer))));
        _ = Charger();
    }

    private async Task Charger()
    {
        var credits = await Boites.Base(_controller.CreditsEnCours);
        if (credits == null) return;
        _grille.Source = credits;
        _total.Text = Format.Montant(Math.Round(credits.Sum(v => v.Solde)));
        _detail.Text = $"{credits.Count} vente(s) à crédit non soldée(s)";
    }

    private async Task EnregistrerPaiement()
    {
        if (_venteSelectionnee == null) return;
        var vente = _venteSelectionnee;
        var montant = Format.Lire(_montant.Text);
        if (await Boites.Action(() => _controller.EnregistrerPaiementCredit(vente.Id, montant, vente.Solde)))
        {
            _montant.Clear();
            _venteSelectionnee = null;
            _enregistrer.IsEnabled = false;
            await Charger();
        }
    }
}

/// <summary>Ligne du tableau des relances (vente à crédit + téléphone du client).</summary>
public class LigneRelance
{
    public Vente Vente { get; set; } = null!;
    public string Telephone { get; set; } = string.Empty;
    public string DerniereRelanceAffichee => Vente.DateDerniereRelance?.ToString("dd/MM/yyyy") ?? "Jamais";
}

/// <summary>Relances : clients ayant un crédit en cours, du plus ancien au plus récent.</summary>
public class RelancesVue : ContentView
{
    private readonly VenteController _venteController = new();
    private readonly ClientController _clientController = new();
    private LigneRelance? _ligneSelectionnee;
    private readonly Label _resume = U.KpiValeur(), _detail = U.KpiDetail();
    private readonly Button _marquer;
    private readonly Tableau _grille;

    public RelancesVue()
    {
        _marquer = U.Bouton("Marquer comme relancé aujourd'hui", async (_, _) => await MarquerRelance());
        _marquer.IsEnabled = false;
        _marquer.HorizontalOptions = Ecran.Selon(LayoutOptions.End, LayoutOptions.Fill);
        _grille = new Tableau(new[]
        {
            Colonne.De<LigneRelance>("Client", GridLength.Star, l => l.Vente.ClientNom, mobile: Mobile.Titre),
            Colonne.De<LigneRelance>("Téléphone", new GridLength(120), l => l.Telephone),
            Colonne.De<LigneRelance>("Numéro", new GridLength(130), l => l.Vente.Numero),
            Colonne.De<LigneRelance>("Date vente", new GridLength(105), l => l.Vente.DateVente.ToString("dd/MM/yyyy", Format.Fr)),
            Colonne.De<LigneRelance>("Jours", new GridLength(70), l => l.Vente.JoursDepuisVente.ToString(), mobile: Mobile.DetailTitre),
            Colonne.De<LigneRelance>("Solde", new GridLength(110), l => Format.Montant(l.Vente.Solde), gras: true, couleur: Couleurs.Avertissement, mobile: Mobile.Valeur),
            Colonne.De<LigneRelance>("Dernière relance", new GridLength(135), l => l.DerniereRelanceAffichee, mobile: Mobile.DetailTitre)
        }, selectionnable: true, messageVide: "Aucun client à relancer");
        _grille.SelectionChangee += (_, o) =>
        {
            _ligneSelectionnee = o as LigneRelance;
            _marquer.IsEnabled = _ligneSelectionnee != null;
        };

        Content = Disposition(
            Fixe(Entete("Relances", "Clients ayant un crédit en cours, du plus ancien au plus récent.",
                U.CarteKpi("Total dû", Couleurs.Avertissement, _resume, _detail))),
            Remplit(_grille),
            Fixe(_marquer));
        _ = Charger();
    }

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_venteController.CreditsEnCours(), _clientController.ChargerTousLesClients()));
        if (donnees.Item1 == null) return;
        var (credits, clients) = donnees;
        var telephonesParId = clients.ToDictionary(c => c.Id, c => c.Telephone);
        var telephonesParNom = clients.GroupBy(c => c.Nom.Trim().ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First().Telephone);

        var lignes = credits.Select(v => new LigneRelance
        {
            Vente = v,
            Telephone = v.ClientId.HasValue && telephonesParId.TryGetValue(v.ClientId.Value, out var telParId)
                ? telParId
                : telephonesParNom.TryGetValue(v.ClientNom.Trim().ToLowerInvariant(), out var telParNom) ? telParNom : ""
        }).OrderByDescending(l => l.Vente.JoursDepuisVente).ToList();

        _grille.Source = lignes;
        _resume.Text = Format.Montant(Math.Round(lignes.Sum(l => l.Vente.Solde)));
        _detail.Text = $"{lignes.Count} client(s) à relancer";
    }

    private async Task MarquerRelance()
    {
        if (_ligneSelectionnee == null) return;
        var id = _ligneSelectionnee.Vente.Id;
        if (await Boites.Action(() => _venteController.MarquerRelance(id)))
        {
            _ligneSelectionnee = null;
            _marquer.IsEnabled = false;
            await Charger();
        }
    }
}

/// <summary>Alertes de stock : produits sous leur seuil d'alerte.</summary>
public class AlertesStockVue : ContentView
{
    private readonly ProduitController _controller = new();
    private readonly Tableau _grille;

    public AlertesStockVue()
    {
        var texteBandeau = new Grid
        {
            ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        texteBandeau.Add(U.Texte("▲", 14, Couleurs.Avertissement), 0);
        texteBandeau.Add(U.Texte("Ces produits ont un stock égal ou inférieur à leur seuil d'alerte.", 13, Color.FromArgb("#92400E")), 1);
        var bandeau = new Border
        {
            BackgroundColor = Couleurs.AvertissementDoux, Stroke = Color.FromArgb("#FDE68A"), StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 }, Padding = new Thickness(14, 10),
            Content = texteBandeau
        };
        _grille = new Tableau(new[]
        {
            Colonne.De<Produit>("Produit", GridLength.Star, p => p.Nom, mobile: Mobile.Titre),
            Colonne.De<Produit>("Stock actuel", new GridLength(120), p => Format.Nombre(p.QuantiteStock), gras: true, couleur: Couleurs.Danger, mobile: Mobile.Valeur),
            Colonne.De<Produit>("Seuil", new GridLength(100), p => Format.Nombre(p.SeuilAlerte), mobile: Mobile.DetailTitre),
            Colonne.De<Produit>("Unité", new GridLength(100), p => p.Unite)
        }, messageVide: "Aucun produit en alerte");

        Content = Disposition(
            Fixe(Entete("Alertes de stock", "Produits à réapprovisionner en priorité.")),
            Fixe(bandeau),
            Remplit(_grille));
        _ = Charger();
    }

    private async Task Charger()
    {
        var produits = await Boites.Base(_controller.ChargerProduitsEnAlerte);
        if (produits != null) _grille.Source = produits;
    }
}

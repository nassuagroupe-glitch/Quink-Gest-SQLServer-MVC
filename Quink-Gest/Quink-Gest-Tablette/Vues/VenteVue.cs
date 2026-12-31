using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Tablette.Ui;
using static QuinkGest.Tablette.Vues.Module;

namespace QuinkGest.Tablette.Vues;

/// <summary>Nouvelle vente : panier à gauche, récapitulatif et encaissement à droite.</summary>
public class VenteVue : ContentView
{
    private static readonly string[] Modes = { "Espèces", "Mobile Money", "Chèque", "Crédit" };
    private const string ClientComptoir = "Client comptoir";

    private readonly VenteController _controller = new();
    private readonly ProduitController _produitController = new();
    private readonly ClientController _clientController = new();
    private readonly Utilisateur _utilisateur;
    private List<Client> _clients = new();

    private readonly ChampListe _produit = new("Choisir un produit");
    private readonly ChampTexte _quantite = new("Quantité", numerique: true);
    private readonly Tableau _panier;
    private readonly Label _total = U.Texte("0 F", 32, Couleurs.Texte, true);
    private readonly ChampTexte _client = new(ClientComptoir);
    private readonly ChampListe _mode = new("Mode de paiement");
    private readonly Button _valider;

    public VenteVue(Utilisateur utilisateur)
    {
        _utilisateur = utilisateur;
        _produit.Liste.ItemDisplayBinding = new Binding(nameof(Produit.Nom));
        _mode.Liste.ItemsSource = Modes;
        _mode.Liste.SelectedIndex = 0;
        _client.Text = ClientComptoir;

        // Ajout au panier
        var ajout = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(120), new ColumnDefinition(GridLength.Auto) }
        };
        var ajouter = U.Bouton("Ajouter au panier", async (_, _) => await AjouterAuPanier());
        if (Ecran.Telephone)
        {
            // Produit sur toute la largeur, puis quantité et bouton.
            ajout.RowSpacing = 8;
            ajout.RowDefinitions = new RowDefinitionCollection { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) };
            ajout.ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) };
            ajout.Add(_produit, 0, 0);
            Grid.SetColumnSpan(_produit, 2);
            ajout.Add(_quantite, 0, 1);
            ajout.Add(ajouter, 1, 1);
        }
        else
        {
            ajout.Add(_produit, 0);
            ajout.Add(_quantite, 1);
            ajout.Add(ajouter, 2);
        }

        _panier = new Tableau(new[]
        {
            Colonne.De<LigneVente>("Produit", GridLength.Star, l => l.NomProduit, mobile: Mobile.Titre),
            Colonne.De<LigneVente>("Unité", new GridLength(90), l => l.Unite),
            Colonne.De<LigneVente>("Quantité", new GridLength(100), l => Format.Nombre(l.Quantite), mobile: Mobile.DetailTitre),
            Colonne.De<LigneVente>("Prix unitaire", new GridLength(130), l => Format.Montant(l.PrixUnitaire), mobile: Mobile.Valeur)
        }, messageVide: "Le panier est vide");

        var gauche = new Grid { RowSpacing = Ecran.Selon(14, 8), RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        gauche.Add(U.Groupe("Ajouter un produit au panier", ajout), 0, 0);
        gauche.Add(_panier, 0, 1);

        if (Ecran.Telephone)
        {
            _valider = U.Bouton("Valider la vente", async (_, _) => await Valider());
            Content = Disposition(
                Fixe(Entete("Nouvelle vente", "Ajoutez les articles puis validez l'encaissement.")),
                Remplit(gauche),
                Fixe(RecapitulatifCompact()));
            _ = Charger();
            return;
        }

        // Récapitulatif
        var cadreTotal = new Border
        {
            BackgroundColor = Couleurs.PrimaireDoux, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(18, 16), Margin = new Thickness(0, 4, 0, 22),
            Content = new VerticalStackLayout { Children = { U.Texte("TOTAL À PAYER", 11, Couleurs.Primaire, true), _total } }
        };
        _total.Margin = new Thickness(0, 4, 0, 0);

        var choixClient = U.BoutonSecondaire("Choisir…", async (_, _) => await ChoisirClient());
        var ligneClient = new Grid
        {
            ColumnSpacing = 8, Margin = new Thickness(0, 0, 0, 16),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        ligneClient.Add(_client, 0);
        ligneClient.Add(choixClient, 1);

        _valider = U.Bouton("Valider la vente", async (_, _) => await Valider());
        _valider.FontSize = 14;
        _valider.HeightRequest = 50;

        var recap = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        recap.Add(new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Children =
                {
                    U.TitreSection("Récapitulatif"), cadreTotal,
                    U.Libelle("Client"), ligneClient,
                    U.Libelle("Mode de paiement"), _mode
                }
            }
        }, 0, 0);
        recap.Add(new VerticalStackLayout { Spacing = 8, Children = { BoutonVider(), _valider } }, 0, 1);

        var corps = new Grid { ColumnSpacing = 20, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(320) } };
        corps.Add(gauche, 0);
        corps.Add(U.Carte(recap, new Thickness(22)), 1);

        Content = Disposition(
            Fixe(Entete("Nouvelle vente", "Ajoutez les articles au panier puis validez l'encaissement.")),
            Remplit(corps));
        _ = Charger();
    }

    /// <summary>Téléphone : total, client et paiement sous le panier, avec des lignes resserrées.</summary>
    private View RecapitulatifCompact()
    {
        var total = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        var libelleTotal = U.Texte("TOTAL À PAYER", 12, Couleurs.Primaire, true);
        libelleTotal.VerticalOptions = _total.VerticalOptions = LayoutOptions.Center;
        _total.FontSize = 20;
        total.Add(libelleTotal, 0);
        total.Add(_total, 1);
        var cadreTotal = new Border
        {
            BackgroundColor = Couleurs.PrimaireDoux, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Padding = new Thickness(12, 6), Content = total
        };

        var champs = new Grid
        {
            ColumnSpacing = 8, RowSpacing = 6,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }
        };
        Label Libelle(string t)
        {
            var l = U.Texte(t, 12, Couleurs.TexteSecondaire, true);
            l.VerticalOptions = LayoutOptions.Center;
            return l;
        }
        champs.Add(Libelle("Client"), 0, 0);
        champs.Add(_client, 1, 0);
        champs.Add(U.BoutonSecondaire("Choisir…", async (_, _) => await ChoisirClient()), 2, 0);
        champs.Add(Libelle("Paiement"), 0, 1);
        champs.Add(_mode, 1, 1);
        Grid.SetColumnSpan(_mode, 2);

        _valider.HeightRequest = 42;
        var vider = BoutonVider();
        vider.HeightRequest = 42;
        var actions = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        actions.Add(vider, 0);
        actions.Add(_valider, 1);
        return U.Carte(new VerticalStackLayout { Spacing = 8, Children = { cadreTotal, champs, actions } }, new Thickness(10));
    }

    private Button BoutonVider() => U.BoutonSecondaire(Ecran.Selon("Vider le panier", "Vider"), async (_, _) => await ViderPanier());

    private async Task ViderPanier()
    {
        if (_controller.Panier.Count == 0 || !await Boites.Confirmer("Retirer tous les articles du panier ?")) return;
        _controller.ViderPanier();
        RafraichirPanier();
    }

    /// <summary>Recharge produits, stocks et clients (retour sur l'écran) ; le panier est conservé.</summary>
    public Task Actualiser() => Charger();

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_produitController.ChargerTousLesProduits(), _clientController.ChargerTousLesClients()));
        if (donnees.Item1 == null) return;
        var choisi = (_produit.Selection as Produit)?.Id;
        _produit.Liste.ItemsSource = donnees.Item1;
        _produit.Selection = donnees.Item1.FirstOrDefault(p => p.Id == choisi);
        _clients = donnees.Item2;
        RafraichirPanier();
    }

    private void RafraichirPanier()
    {
        _panier.Source = null;
        _panier.Source = _controller.Panier.ToList();
        _total.Text = Format.Montant(Math.Round(_controller.Total));
    }

    private async Task AjouterAuPanier()
    {
        if (_produit.Selection is not Produit produit)
        {
            await Boites.Message("Erreur", "Veuillez sélectionner un produit");
            return;
        }
        var (succes, message) = _controller.AjouterAuPanier(produit, Format.Lire(_quantite.Text));
        if (!succes) await Boites.Message("Erreur", message);
        RafraichirPanier();
        _quantite.Clear();
    }

    /// <summary>Liste des clients enregistrés (la saisie libre d'un nom reste possible, comme sur le PC).</summary>
    private async Task ChoisirClient()
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page == null) return;
        var noms = new[] { ClientComptoir }.Concat(_clients.Select(c => c.Nom)).ToArray();
        var choix = await page.DisplayActionSheetAsync("Client", "Annuler", null, noms);
        if (!string.IsNullOrEmpty(choix) && choix != "Annuler") _client.Text = choix;
    }

    private async Task Valider()
    {
        var mode = _mode.Selection as string ?? "Espèces";
        var nomSaisi = string.IsNullOrWhiteSpace(_client.Text) ? ClientComptoir : _client.Text.Trim();
        var client = _clients.FirstOrDefault(c => string.Equals(c.Nom.Trim(), nomSaisi, StringComparison.OrdinalIgnoreCase));
        var clientNom = client?.Nom ?? nomSaisi;
        var vendeur = _utilisateur.NomComplet;

        _valider.IsEnabled = false;
        try
        {
            var resultat = await Boites.Base(() => _controller.ValiderVente(clientNom, client?.Id, mode, vendeur));
            if (resultat.message == null) return;
            await Boites.Resultat(resultat.succes, resultat.message);
            if (resultat.succes)
            {
                // Prêt pour la vente suivante : stocks rechargés, client et paiement par défaut.
                _client.Text = ClientComptoir;
                _mode.Liste.SelectedIndex = 0;
                _quantite.Clear();
                _produit.Selection = null;
            }
            // Même après un refus : le stock a pu changer sur un autre appareil.
            await Charger();
        }
        finally
        {
            _valider.IsEnabled = true;
        }
    }
}

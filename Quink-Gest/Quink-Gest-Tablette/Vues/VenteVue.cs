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
        ajout.Add(_produit, 0);
        ajout.Add(_quantite, 1);
        ajout.Add(U.Bouton("Ajouter au panier", async (_, _) => await AjouterAuPanier()), 2);

        _panier = new Tableau(new[]
        {
            Colonne.De<LigneVente>("Produit", GridLength.Star, l => l.NomProduit),
            Colonne.De<LigneVente>("Unité", new GridLength(90), l => l.Unite),
            Colonne.De<LigneVente>("Quantité", new GridLength(100), l => Format.Nombre(l.Quantite)),
            Colonne.De<LigneVente>("Prix unitaire", new GridLength(130), l => Format.Montant(l.PrixUnitaire))
        }, messageVide: "Le panier est vide");

        var gauche = new Grid { RowSpacing = 14, RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        gauche.Add(U.Groupe("Ajouter un produit au panier", ajout), 0, 0);
        gauche.Add(_panier, 0, 1);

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
        recap.Add(_valider, 0, 1);

        var corps = new Grid { ColumnSpacing = 20, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(320) } };
        corps.Add(gauche, 0);
        corps.Add(U.Carte(recap, new Thickness(22)), 1);

        Content = Disposition(
            Fixe(Entete("Nouvelle vente", "Ajoutez les articles au panier puis validez l'encaissement.")),
            Remplit(corps));
        _ = Charger();
    }

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_produitController.ChargerTousLesProduits(), _clientController.ChargerTousLesClients()));
        if (donnees.Item1 == null) return;
        _produit.Liste.ItemsSource = donnees.Item1;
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
                await Charger();
            }
        }
        finally
        {
            _valider.IsEnabled = true;
        }
    }
}

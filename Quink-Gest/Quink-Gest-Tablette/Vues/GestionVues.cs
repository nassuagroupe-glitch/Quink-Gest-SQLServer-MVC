using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Tablette.Ui;
using static QuinkGest.Tablette.Vues.Module;

namespace QuinkGest.Tablette.Vues;

/// <summary>Produits et stock : catalogue, ajout/modification/suppression, réapprovisionnement.</summary>
public class ProduitsVue : ContentView
{
    private static readonly string[] Unites = { "piece", "metre", "kg", "litre", "sachet" };

    private readonly ProduitController _controller = new();
    private readonly FournisseurController _fournisseurController = new();
    private Produit? _produitSelectionne;

    private readonly Label _titreFormulaire = U.TitreSection("Nouveau produit");
    private readonly ChampTexte _nom = new("Nom", 190);
    private readonly ChampTexte _reference = new("Référence", 120);
    private readonly ChampTexte _categorie = new("Catégorie", 140);
    private readonly ChampListe _unite = new("Unité", 110);
    private readonly ChampTexte _prixAchat = new("Prix d'achat", 110, numerique: true);
    private readonly ChampTexte _prixVente = new("Prix de vente", 110, numerique: true);
    private readonly ChampTexte _stockInitial = new("Stock initial", 110, numerique: true);
    private readonly ChampTexte _seuil = new("Seuil d'alerte", 110, numerique: true);
    private readonly Button _ajouter, _modifier, _supprimer, _nouveau;
    private readonly GroupeRepliable _formulaire;

    private readonly ChampListe _produitReappro = new("Produit reçu", 220);
    private readonly ChampListe _fournisseurReappro = new("Fournisseur", 200);
    private readonly ChampTexte _quantiteReappro = new("Quantité reçue", 130, numerique: true);

    private readonly Tableau _grille;

    public ProduitsVue()
    {
        _unite.Liste.ItemsSource = Unites;
        _unite.Liste.SelectedIndex = 0;
        _produitReappro.Liste.ItemDisplayBinding = new Binding(nameof(Produit.Nom));
        _fournisseurReappro.Liste.ItemDisplayBinding = new Binding(nameof(Fournisseur.Nom));

        _ajouter = U.Bouton("Ajouter", async (_, _) => await Ajouter());
        _modifier = U.BoutonSecondaire("Modifier", async (_, _) => await Modifier());
        _supprimer = U.BoutonDanger("Supprimer", async (_, _) => await Supprimer());
        _nouveau = U.BoutonSecondaire("Nouveau", (_, _) => ViderFormulaire());
        _modifier.IsEnabled = _supprimer.IsEnabled = _nouveau.IsEnabled = false;

        _grille = new Tableau(new[]
        {
            Colonne.De<Produit>("Nom", new GridLength(2, GridUnitType.Star), p => p.Nom, mobile: Mobile.Titre),
            Colonne.De<Produit>("Catégorie", GridLength.Star, p => p.Categorie),
            Colonne.De<Produit>("Unité", new GridLength(90), p => p.Unite),
            Colonne.De<Produit>("Prix de vente", new GridLength(130), p => Format.Montant(p.PrixVente), mobile: Mobile.Valeur),
            Colonne.De<Produit>("Stock", new GridLength(100), p => Format.Nombre(p.QuantiteStock), mobile: Mobile.DetailTitre),
            Colonne.De<Produit>("Seuil", new GridLength(90), p => Format.Nombre(p.SeuilAlerte), mobile: Mobile.DetailTitre)
        }, selectionnable: true, messageVide: "Aucun produit enregistré");
        _grille.SelectionChangee += (_, o) => Selectionner(o as Produit);

        _formulaire = new GroupeRepliable(_titreFormulaire, U.Rangee(_nom, _reference, _categorie, _unite, _prixAchat, _prixVente,
            _stockInitial, _seuil, _ajouter, _modifier, _supprimer, _nouveau));
        Content = Disposition(
            Fixe(Entete("Produits & stock", "Gérez le catalogue, les prix de vente et les niveaux de stock.")),
            Fixe(_formulaire),
            Fixe(new GroupeRepliable("Réapprovisionner", U.Rangee(_produitReappro, _fournisseurReappro, _quantiteReappro,
                U.Bouton("Réapprovisionner", async (_, _) => await Reapprovisionner())))),
            Remplit(_grille));

        _ = Charger();
    }

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_controller.ChargerTousLesProduits(), _fournisseurController.ChargerTousLesFournisseurs()));
        if (donnees.Item1 == null) return;
        _grille.Source = donnees.Item1;
        _produitReappro.Liste.ItemsSource = donnees.Item1;
        _fournisseurReappro.Liste.ItemsSource = donnees.Item2;
    }

    private Produit LireFormulaire(int id = 0, int fournisseurId = 0) => new()
    {
        Id = id,
        Nom = _nom.Text,
        Reference = _reference.Text,
        Categorie = _categorie.Text,
        Unite = _unite.Selection as string ?? "piece",
        PrixAchat = Format.Lire(_prixAchat.Text),
        PrixVente = Format.Lire(_prixVente.Text),
        QuantiteStock = Format.Lire(_stockInitial.Text),
        SeuilAlerte = Format.Lire(_seuil.Text, 5),
        FournisseurId = fournisseurId
    };

    private async Task Ajouter()
    {
        var produit = LireFormulaire();
        if (await Boites.Action(() => _controller.AjouterProduit(produit)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private void Selectionner(Produit? produit)
    {
        _produitSelectionne = produit;
        if (produit == null) return;
        _formulaire.Ouvrir();
        _titreFormulaire.Text = $"Modifier « {produit.Nom} »";
        _nom.Text = produit.Nom;
        _reference.Text = produit.Reference;
        _categorie.Text = produit.Categorie;
        _prixAchat.Text = Format.Nombre(produit.PrixAchat).Replace(" ", "");
        _prixVente.Text = Format.Nombre(produit.PrixVente).Replace(" ", "");
        _stockInitial.Text = Format.Nombre(produit.QuantiteStock).Replace(" ", "");
        _seuil.Text = Format.Nombre(produit.SeuilAlerte).Replace(" ", "");
        _unite.Liste.SelectedItem = Unites.Contains(produit.Unite) ? produit.Unite : Unites[0];
        _ajouter.IsEnabled = false;
        _modifier.IsEnabled = _supprimer.IsEnabled = _nouveau.IsEnabled = true;
        _stockInitial.IsEnabled = false;
    }

    private async Task Modifier()
    {
        if (_produitSelectionne == null) return;
        var produit = LireFormulaire(_produitSelectionne.Id, _produitSelectionne.FournisseurId);
        if (await Boites.Action(() => _controller.ModifierProduit(produit)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private async Task Supprimer()
    {
        if (_produitSelectionne == null) return;
        if (!await Boites.Confirmer($"Supprimer définitivement « {_produitSelectionne.Nom} » ?")) return;
        var id = _produitSelectionne.Id;
        if (await Boites.Action(() => _controller.SupprimerProduit(id)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private void ViderFormulaire()
    {
        _produitSelectionne = null;
        _grille.Selection = null;
        _titreFormulaire.Text = "Nouveau produit";
        foreach (var c in new[] { _nom, _reference, _categorie, _prixAchat, _prixVente, _stockInitial, _seuil }) c.Clear();
        _unite.Liste.SelectedIndex = 0;
        _stockInitial.IsEnabled = true;
        _ajouter.IsEnabled = true;
        _modifier.IsEnabled = _supprimer.IsEnabled = _nouveau.IsEnabled = false;
    }

    private async Task Reapprovisionner()
    {
        if (_produitReappro.Selection is not Produit produit)
        {
            await Boites.Message("Erreur", "Veuillez sélectionner un produit");
            return;
        }
        var fournisseurId = (_fournisseurReappro.Selection as Fournisseur)?.Id ?? 0;
        var quantite = Format.Lire(_quantiteReappro.Text);
        if (await Boites.Action(() => _controller.Reapprovisionner(produit.Id, quantite, fournisseurId)))
        {
            _quantiteReappro.Clear();
            await Charger();
        }
    }
}

/// <summary>Clients : coordonnées utilisées pour les ventes à crédit et les relances.</summary>
public class ClientsVue : ContentView
{
    private readonly ClientController _controller = new();
    private Client? _clientSelectionne;

    private readonly Label _titreFormulaire = U.TitreSection("Nouveau client");
    private readonly ChampTexte _nom = new("Nom", 170);
    private readonly ChampTexte _telephone = new("Téléphone", 140);
    private readonly ChampTexte _adresse = new("Adresse", 170);
    private readonly ChampTexte _email = new("Email", 180);
    private readonly Button _ajouter, _modifier, _supprimer, _nouveau;
    private readonly GroupeRepliable _formulaire;
    private readonly Tableau _grille;

    public ClientsVue()
    {
        _telephone.Entree.Keyboard = Keyboard.Telephone;
        _email.Entree.Keyboard = Keyboard.Email;
        _ajouter = U.Bouton("Ajouter", async (_, _) => await Ajouter());
        _modifier = U.BoutonSecondaire("Modifier", async (_, _) => await Modifier());
        _supprimer = U.BoutonDanger("Supprimer", async (_, _) => await Supprimer());
        _nouveau = U.BoutonSecondaire("Nouveau", (_, _) => ViderFormulaire());
        _modifier.IsEnabled = _supprimer.IsEnabled = _nouveau.IsEnabled = false;

        _grille = new Tableau(new[]
        {
            Colonne.De<Client>("Nom", GridLength.Star, c => c.Nom, mobile: Mobile.Titre),
            Colonne.De<Client>("Téléphone", new GridLength(140), c => c.Telephone, mobile: Mobile.Valeur),
            Colonne.De<Client>("Adresse", GridLength.Star, c => c.Adresse),
            Colonne.De<Client>("Email", GridLength.Star, c => c.Email)
        }, selectionnable: true, messageVide: "Aucun client enregistré");
        _grille.SelectionChangee += (_, o) => Selectionner(o as Client);

        _formulaire = new GroupeRepliable(_titreFormulaire, U.Rangee(_nom, _telephone, _adresse, _email, _ajouter, _modifier, _supprimer, _nouveau));
        Content = Disposition(
            Fixe(Entete("Clients", "Fichier clients : coordonnées utilisées pour les ventes à crédit et les relances.")),
            Fixe(_formulaire),
            Remplit(_grille));
        _ = Charger();
    }

    private async Task Charger()
    {
        var clients = await Boites.Base(_controller.ChargerTousLesClients);
        if (clients != null) _grille.Source = clients;
    }

    private Client LireFormulaire(int id = 0) => new()
    {
        Id = id, Nom = _nom.Text, Telephone = _telephone.Text, Adresse = _adresse.Text, Email = _email.Text
    };

    private async Task Ajouter()
    {
        var client = LireFormulaire();
        if (await Boites.Action(() => _controller.AjouterClient(client)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private void Selectionner(Client? client)
    {
        _clientSelectionne = client;
        if (client == null) return;
        _formulaire.Ouvrir();
        _titreFormulaire.Text = $"Modifier « {client.Nom} »";
        _nom.Text = client.Nom;
        _telephone.Text = client.Telephone;
        _adresse.Text = client.Adresse;
        _email.Text = client.Email;
        _ajouter.IsEnabled = false;
        _modifier.IsEnabled = _supprimer.IsEnabled = _nouveau.IsEnabled = true;
    }

    private async Task Modifier()
    {
        if (_clientSelectionne == null) return;
        var client = LireFormulaire(_clientSelectionne.Id);
        if (await Boites.Action(() => _controller.ModifierClient(client)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private async Task Supprimer()
    {
        if (_clientSelectionne == null) return;
        if (!await Boites.Confirmer($"Supprimer définitivement « {_clientSelectionne.Nom} » ?")) return;
        var id = _clientSelectionne.Id;
        if (await Boites.Action(() => _controller.SupprimerClient(id)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private void ViderFormulaire()
    {
        _clientSelectionne = null;
        _grille.Selection = null;
        _titreFormulaire.Text = "Nouveau client";
        foreach (var c in new[] { _nom, _telephone, _adresse, _email }) c.Clear();
        _ajouter.IsEnabled = true;
        _modifier.IsEnabled = _supprimer.IsEnabled = _nouveau.IsEnabled = false;
    }
}

/// <summary>Fournisseurs : partenaires d'approvisionnement.</summary>
public class FournisseursVue : ContentView
{
    private readonly FournisseurController _controller = new();
    private readonly ChampTexte _nom = new("Nom", 170);
    private readonly ChampTexte _telephone = new("Téléphone", 140);
    private readonly ChampTexte _adresse = new("Adresse", 170);
    private readonly ChampTexte _contact = new("Personne à contacter", 170);
    private readonly Tableau _grille;

    public FournisseursVue()
    {
        _telephone.Entree.Keyboard = Keyboard.Telephone;
        _grille = new Tableau(new[]
        {
            Colonne.De<Fournisseur>("Nom", GridLength.Star, f => f.Nom, mobile: Mobile.Titre),
            Colonne.De<Fournisseur>("Téléphone", new GridLength(140), f => f.Telephone, mobile: Mobile.Valeur),
            Colonne.De<Fournisseur>("Adresse", GridLength.Star, f => f.Adresse),
            Colonne.De<Fournisseur>("Contact", GridLength.Star, f => f.Contact)
        }, messageVide: "Aucun fournisseur enregistré");

        Content = Disposition(
            Fixe(Entete("Fournisseurs", "Vos partenaires d'approvisionnement et leurs contacts.")),
            Fixe(new GroupeRepliable("Nouveau fournisseur", U.Rangee(_nom, _telephone, _adresse, _contact,
                U.Bouton("Ajouter", async (_, _) => await Ajouter())))),
            Remplit(_grille));
        _ = Charger();
    }

    private async Task Charger()
    {
        var fournisseurs = await Boites.Base(_controller.ChargerTousLesFournisseurs);
        if (fournisseurs != null) _grille.Source = fournisseurs;
    }

    private async Task Ajouter()
    {
        var fournisseur = new Fournisseur { Nom = _nom.Text, Telephone = _telephone.Text, Adresse = _adresse.Text, Contact = _contact.Text };
        if (await Boites.Action(() => _controller.AjouterFournisseur(fournisseur)))
        {
            foreach (var c in new[] { _nom, _telephone, _adresse, _contact }) c.Clear();
            await Charger();
        }
    }
}

/// <summary>Dépenses : charges et frais courants, total du mois en cours.</summary>
public class DepensesVue : ContentView
{
    private readonly DepenseController _controller = new();
    private Depense? _depenseSelectionnee;
    private readonly ChampTexte _description = new("Description", 230);
    private readonly ChampTexte _categorie = new("Catégorie", 150);
    private readonly ChampTexte _montant = new("Montant", 120, numerique: true);
    private readonly Button _supprimer;
    private readonly Label _totalMois = U.KpiValeur();
    private readonly Tableau _grille;

    public DepensesVue()
    {
        _supprimer = U.BoutonDanger("Supprimer", async (_, _) => await Supprimer());
        _supprimer.IsEnabled = false;
        _grille = new Tableau(new[]
        {
            Colonne.De<Depense>("Date", new GridLength(110), d => d.DateDepense.ToString("dd/MM/yyyy", Format.Fr)),
            Colonne.De<Depense>("Description", new GridLength(2, GridUnitType.Star), d => d.Description, mobile: Mobile.Titre),
            Colonne.De<Depense>("Catégorie", GridLength.Star, d => d.Categorie),
            Colonne.De<Depense>("Montant", new GridLength(130), d => Format.Montant(d.Montant), mobile: Mobile.Valeur)
        }, selectionnable: true, messageVide: "Aucune dépense enregistrée");
        var formulaire = new GroupeRepliable("Nouvelle dépense", U.Rangee(_description, _categorie, _montant,
            U.Bouton("Ajouter", async (_, _) => await Ajouter()), _supprimer));
        _grille.SelectionChangee += (_, o) =>
        {
            _depenseSelectionnee = o as Depense;
            if (_depenseSelectionnee != null) formulaire.Ouvrir();
            _supprimer.IsEnabled = _depenseSelectionnee != null;
        };

        Content = Disposition(
            Fixe(Entete("Dépenses", "Enregistrez les charges et frais courants du commerce.",
                U.CarteKpi("Total du mois en cours", Couleurs.Danger, _totalMois))),
            Fixe(formulaire),
            Remplit(_grille));
        _ = Charger();
    }

    private async Task Charger()
    {
        var donnees = await Boites.Base(() => (_controller.ChargerToutesLesDepenses(), _controller.TotalDuMoisEnCours()));
        if (donnees.Item1 == null) return;
        _grille.Source = donnees.Item1;
        _totalMois.Text = Format.Montant(Math.Round(donnees.Item2));
    }

    private async Task Ajouter()
    {
        var depense = new Depense { Description = _description.Text, Categorie = _categorie.Text, Montant = Format.Lire(_montant.Text) };
        if (await Boites.Action(() => _controller.AjouterDepense(depense)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private async Task Supprimer()
    {
        if (_depenseSelectionnee == null) return;
        if (!await Boites.Confirmer($"Supprimer définitivement la dépense « {_depenseSelectionnee.Description} » ?")) return;
        var id = _depenseSelectionnee.Id;
        if (await Boites.Action(() => _controller.SupprimerDepense(id)))
        {
            ViderFormulaire();
            await Charger();
        }
    }

    private void ViderFormulaire()
    {
        _depenseSelectionnee = null;
        _grille.Selection = null;
        _description.Clear();
        _categorie.Clear();
        _montant.Clear();
        _supprimer.IsEnabled = false;
    }
}

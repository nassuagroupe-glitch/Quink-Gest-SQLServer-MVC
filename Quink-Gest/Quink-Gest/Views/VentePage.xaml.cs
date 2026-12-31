using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Views
{
    /// <summary>
    /// Vue de vente au comptoir : composition du panier puis validation.
    /// Ne fait aucun accès SQLite direct, tout passe par VenteController.
    /// </summary>
    public partial class VentePage : UserControl
    {
        private readonly VenteController _controller = new VenteController();
        private readonly ProduitController _produitController = new ProduitController();
        private readonly ClientController _clientController = new ClientController();
        private readonly Utilisateur _utilisateurConnecte;

        public VentePage(Utilisateur utilisateur)
        {
            InitializeComponent();
            _utilisateurConnecte = utilisateur;
            ChampProduit.ItemsSource = _produitController.ChargerTousLesProduits();
            ChampClient.ItemsSource = _clientController.ChargerTousLesClients();
            RafraichirTotal();
        }

        /// <summary>Recharge produits, stocks et clients (retour sur la page) ; panier et saisie sont conservés.</summary>
        public void Actualiser()
        {
            var produitId = (ChampProduit.SelectedItem as Produit)?.Id;
            var produits = _produitController.ChargerTousLesProduits();
            ChampProduit.ItemsSource = produits;
            ChampProduit.SelectedItem = produits.FirstOrDefault(p => p.Id == produitId);

            var clientId = (ChampClient.SelectedItem as Client)?.Id;
            var nomSaisi = ChampClient.Text;
            var clients = _clientController.ChargerTousLesClients();
            ChampClient.ItemsSource = clients;
            ChampClient.SelectedItem = clients.FirstOrDefault(c => c.Id == clientId);
            if (ChampClient.SelectedItem == null) ChampClient.Text = nomSaisi;
        }

        private void RafraichirTotal()
        {
            GrillePanier.ItemsSource = null;
            GrillePanier.ItemsSource = _controller.Panier;
            TexteTotal.Text = $"{_controller.Total:N0} F";
        }

        private void BoutonAjouterPanier_Click(object sender, RoutedEventArgs e)
        {
            if (ChampProduit.SelectedItem is not Produit produit)
            {
                MessageBox.Show("Veuillez sélectionner un produit", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var quantite = double.TryParse(ChampQuantite.Text, out var q) ? q : 0;
            var (succes, message) = _controller.AjouterAuPanier(produit, quantite);

            if (!succes)
                MessageBox.Show(message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);

            RafraichirTotal();
            ChampQuantite.Clear();
        }

        private void BoutonViderPanier_Click(object sender, RoutedEventArgs e)
        {
            if (_controller.Panier.Count == 0) return;
            if (MessageBox.Show("Retirer tous les articles du panier ?", "Confirmation",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _controller.ViderPanier();
            RafraichirTotal();
        }

        private void BoutonValider_Click(object sender, RoutedEventArgs e)
        {
            var modePaiement = (ChampModePaiement.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Espèces";

            // Un nom tapé au clavier est rattaché au client enregistré du même nom.
            var clientSelectionne = ChampClient.SelectedItem as Client
                ?? (ChampClient.ItemsSource as IEnumerable<Client>)?.FirstOrDefault(c =>
                    string.Equals(c.Nom.Trim(), ChampClient.Text.Trim(), StringComparison.CurrentCultureIgnoreCase));
            var clientNom = clientSelectionne?.Nom ?? ChampClient.Text;

            var (succes, message, venteId) = _controller.ValiderVente(
                clientNom, clientSelectionne?.Id, modePaiement, _utilisateurConnecte.NomComplet);

            MessageBox.Show(message, succes ? "Succès" : "Erreur",
                MessageBoxButton.OK, succes ? MessageBoxImage.Information : MessageBoxImage.Warning);

            if (succes)
            {
                // Page prête pour la vente suivante : stocks rechargés, client et paiement remis par défaut.
                ChampProduit.ItemsSource = _produitController.ChargerTousLesProduits();
                ChampClient.SelectedItem = null;
                ChampClient.Text = "Client comptoir";
                ChampModePaiement.SelectedIndex = 0;
                ChampQuantite.Clear();
                RafraichirTotal();
            }
            else
            {
                // Le stock a pu changer sur un autre poste : les quantités disponibles sont relues.
                Actualiser();
            }
        }
    }
}

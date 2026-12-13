using System;
using System.Globalization;
using System.Windows;
using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Views
{
    /// <summary>
    /// Vue principale : tableau de bord donnant accès aux modules
    /// (vente, produits/stock, fournisseurs, historique, alertes).
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly Utilisateur _utilisateurConnecte;
        private readonly VenteController _venteController = new VenteController();

        public MainWindow(Utilisateur utilisateur)
        {
            InitializeComponent();
            _utilisateurConnecte = utilisateur;
            var nom = string.IsNullOrWhiteSpace(utilisateur.NomComplet) ? utilisateur.NomUtilisateur : utilisateur.NomComplet;
            TexteBienvenue.Text = $"Bonjour, {nom}";
            TexteUtilisateur.Text = nom;
            TexteRole.Text = utilisateur.Role switch
            {
                "gerant" => "Gérant",
                "vendeur" => "Vendeur",
                _ => utilisateur.Role
            };
            TexteInitiale.Text = string.IsNullOrEmpty(nom) ? "?" : nom.Substring(0, 1).ToUpperInvariant();

            var culture = new CultureInfo("fr-FR");
            var date = DateTime.Now.ToString("dddd d MMMM yyyy", culture);
            TexteDate.Text = culture.TextInfo.ToUpper(date[0]) + date.Substring(1);

            TexteVenteJour.Text = $"{_venteController.TotalVenduAujourdhui():N0} F";
        }

        private void BoutonVente_Click(object sender, RoutedEventArgs e) =>
            new VenteWindow(_utilisateurConnecte).Show();

        private void BoutonProduits_Click(object sender, RoutedEventArgs e) => new ProduitsWindow().Show();
        private void BoutonFournisseurs_Click(object sender, RoutedEventArgs e) => new FournisseursWindow().Show();
        private void BoutonClients_Click(object sender, RoutedEventArgs e) => new ClientsWindow().Show();
        private void BoutonHistorique_Click(object sender, RoutedEventArgs e) => new HistoriqueVentesWindow().Show();
        private void BoutonDepenses_Click(object sender, RoutedEventArgs e) => new DepensesWindow().Show();
        private void BoutonAlertes_Click(object sender, RoutedEventArgs e) => new AlertesStockWindow().Show();
        private void BoutonParametres_Click(object sender, RoutedEventArgs e) => new ParametresWindow(_utilisateurConnecte).Show();
        private void BoutonEtablissement_Click(object sender, RoutedEventArgs e) => new EtablissementWindow().Show();

        private void BoutonRapportCaisse_Click(object sender, RoutedEventArgs e) => new RapportCaisseWindow().Show();

        private void BoutonCredit_Click(object sender, RoutedEventArgs e) => new CreditWindow().Show();

        private void BoutonRelances_Click(object sender, RoutedEventArgs e) => new RelancesWindow().Show();

        private void BoutonDeconnexion_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}

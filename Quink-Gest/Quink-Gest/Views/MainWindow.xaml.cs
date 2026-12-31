using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Views
{
    /// <summary>
    /// Fenêtre principale : menu latéral de navigation et zone de contenu
    /// dans laquelle s'affichent le tableau de bord et les modules (pages).
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly Utilisateur _utilisateurConnecte;
        private readonly Dictionary<RadioButton, Func<FrameworkElement>> _pages;
        private readonly Dictionary<string, RadioButton> _modules;

        // La page de vente est conservée pour ne pas perdre un panier en cours en changeant de module.
        private VentePage? _pageVente;

        public MainWindow(Utilisateur utilisateur)
        {
            InitializeComponent();
            _utilisateurConnecte = utilisateur;

            var nom = string.IsNullOrWhiteSpace(utilisateur.NomComplet) ? utilisateur.NomUtilisateur : utilisateur.NomComplet;
            TexteUtilisateur.Text = nom;
            TexteRole.Text = utilisateur.Role switch
            {
                "gerant" => "Gérant",
                "vendeur" => "Vendeur",
                _ => utilisateur.Role
            };
            TexteInitiale.Text = string.IsNullOrEmpty(nom) ? "?" : nom.Substring(0, 1).ToUpperInvariant();

            _pages = new Dictionary<RadioButton, Func<FrameworkElement>>
            {
                [MenuTableauDeBord] = CreerTableauDeBord,
                [MenuVente] = OuvrirVente,
                [MenuProduits] = () => new ProduitsPage(),
                [MenuClients] = () => new ClientsPage(),
                [MenuFournisseurs] = () => new FournisseursPage(),
                [MenuDepenses] = () => new DepensesPage(),
                [MenuHistorique] = () => new HistoriqueVentesPage(),
                [MenuRapportCaisse] = () => new RapportCaissePage(),
                [MenuCredits] = () => new CreditPage(),
                [MenuRelances] = () => new RelancesPage(),
                [MenuAlertes] = () => new AlertesStockPage(),
                [MenuParametres] = () => new ParametresPage(_utilisateurConnecte),
                [MenuEtablissement] = () => new EtablissementPage()
            };

            _modules = new Dictionary<string, RadioButton>
            {
                ["TableauDeBord"] = MenuTableauDeBord,
                ["Vente"] = MenuVente,
                ["Produits"] = MenuProduits,
                ["Historique"] = MenuHistorique,
                ["RapportCaisse"] = MenuRapportCaisse,
                ["Credits"] = MenuCredits,
                ["Relances"] = MenuRelances,
                ["Alertes"] = MenuAlertes
            };

            MenuTableauDeBord.IsChecked = true;
        }

        /// <summary>Ouvre un module par son nom (utilisé par les raccourcis du tableau de bord).</summary>
        public void Naviguer(string module)
        {
            if (!_modules.TryGetValue(module, out var element)) return;
            if (element.IsChecked == true)
                Afficher(element);
            else
                element.IsChecked = true;
        }

        private void Menu_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton element && _pages != null)
                Afficher(element);
        }

        private void Afficher(RadioButton element)
        {
            try
            {
                ZoneContenu.Content = _pages[element]();
                Title = $"QuinkGest — {element.Content}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Impossible d'ouvrir « {element.Content} » : {ex.Message}", "Erreur",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>Au retour sur la vente, les listes sont rechargées (client ou produit ajouté entre-temps).</summary>
        private FrameworkElement OuvrirVente()
        {
            if (_pageVente == null) _pageVente = new VentePage(_utilisateurConnecte);
            else _pageVente.Actualiser();
            return _pageVente;
        }

        private FrameworkElement CreerTableauDeBord()
        {
            var page = new TableauDeBordPage(_utilisateurConnecte, Naviguer);
            page.DonneesChargees += MettreAJourPastilles;
            return page;
        }

        /// <summary>Pastilles du menu : nombre de produits en alerte et de crédits non soldés.</summary>
        private void MettreAJourPastilles(TableauDeBord donnees)
        {
            AutomationProperties.SetHelpText(MenuAlertes, donnees.NombreAlertes > 0 ? donnees.NombreAlertes.ToString() : "");
            AutomationProperties.SetHelpText(MenuCredits, donnees.NombreCredits > 0 ? donnees.NombreCredits.ToString() : "");
        }

        private void BoutonDeconnexion_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}

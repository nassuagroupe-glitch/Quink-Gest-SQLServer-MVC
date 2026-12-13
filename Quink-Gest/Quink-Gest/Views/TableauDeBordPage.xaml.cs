using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Views
{
    /// <summary>
    /// Tableau de bord : indicateurs clés et graphiques (ventes, crédits, stock).
    /// Les données viennent de TableauDeBordController ; la navigation est déléguée à la fenêtre principale.
    /// </summary>
    public partial class TableauDeBordPage : UserControl
    {
        private static readonly CultureInfo Fr = new("fr-FR");
        private static readonly Brush TexteHausse = new SolidColorBrush(Color.FromRgb(0x00, 0x6C, 0x10));
        private static readonly Brush TexteBaisse = new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C));

        private readonly TableauDeBordController _controller = new TableauDeBordController();
        private readonly Action<string> _naviguer;

        /// <summary>Déclenché après chaque chargement (la fenêtre principale met à jour ses pastilles).</summary>
        public event Action<TableauDeBord>? DonneesChargees;

        public TableauDeBordPage(Utilisateur utilisateur, Action<string> naviguer)
        {
            InitializeComponent();
            _naviguer = naviguer;

            var nom = string.IsNullOrWhiteSpace(utilisateur.NomComplet) ? utilisateur.NomUtilisateur : utilisateur.NomComplet;
            TexteBienvenue.Text = $"Bonjour, {nom}";
            var date = DateTime.Now.ToString("dddd d MMMM yyyy", Fr);
            TexteDate.Text = char.ToUpper(date[0], Fr) + date[1..];

            Loaded += (_, _) => Charger();
        }

        public void Charger()
        {
            TableauDeBord d;
            try
            {
                d = _controller.Charger();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Impossible de charger le tableau de bord : {ex.Message}", "Erreur",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Ventes du jour + variation par rapport à la veille
            TexteVentesJour.Text = Montant(d.VentesJour);
            if (d.VentesHier > 0)
            {
                var variation = (d.VentesJour - d.VentesHier) / d.VentesHier;
                var hausse = variation >= 0;
                FlecheDelta.Visibility = Visibility.Visible;
                FlecheDelta.Data = Geometry.Parse(hausse ? "M5,0 L10,7 H0 Z" : "M0,0 H10 L5,7 Z");
                FlecheDelta.Fill = hausse ? TexteHausse : TexteBaisse;
                TexteDeltaJour.Foreground = hausse ? TexteHausse : TexteBaisse;
                TexteDeltaJour.Text = $"{(hausse ? "+" : "−")}{Math.Abs(variation):0 %} vs hier";
                TexteNombreVentesJour.Text = $" · {d.NombreVentesJour} vente(s)";
            }
            else
            {
                FlecheDelta.Visibility = Visibility.Collapsed;
                TexteDeltaJour.Text = "";
                TexteNombreVentesJour.Text = $"{d.NombreVentesJour} vente(s) aujourd'hui";
            }

            TexteVentesMois.Text = Montant(d.VentesMois);
            TexteDetailMois.Text = $"{d.NombreVentesMois} vente(s) · dépenses {Montant(d.DepensesMois)}";

            TexteCredits.Text = Montant(d.CreditsEnCours);
            TexteDetailCredits.Text = d.NombreCredits == 0 ? "Aucun crédit en attente" : $"{d.NombreCredits} vente(s) non soldée(s)";

            TexteValeurStock.Text = Montant(d.ValeurStock);
            IconeAlerteStock.Visibility = d.NombreAlertes > 0 ? Visibility.Visible : Visibility.Collapsed;
            TexteDetailStock.Text = d.NombreAlertes > 0
                ? $"{d.NombreAlertes} produit(s) en alerte sur {d.NombreProduits}"
                : $"{d.NombreProduits} produit(s), aucun en alerte";

            // Graphiques
            var total14 = 0.0;
            foreach (var p in d.Ventes14Jours) total14 += p.Total;
            TexteSousTitreVentes.Text = $"Chiffre d'affaires quotidien · {Montant(total14)} sur la période";
            GraphiqueVentes.Afficher(d.Ventes14Jours);
            BarresModes.Afficher(d.ModesPaiement30Jours, "Aucune vente sur 30 jours");
            BarresProduits.Afficher(d.MeilleuresVentes30Jours, "Aucune vente sur 30 jours");
            BarresCredits.Afficher(d.CreditsParAnciennete, "Aucun crédit en cours");
            JaugesStock.Afficher(d.StockASurveiller);

            GrilleDernieresVentes.ItemsSource = d.DernieresVentes;
            var aucune = d.DernieresVentes.Count == 0;
            GrilleDernieresVentes.Visibility = aucune ? Visibility.Collapsed : Visibility.Visible;
            TexteAucuneVente.Visibility = aucune ? Visibility.Visible : Visibility.Collapsed;

            DonneesChargees?.Invoke(d);
        }

        private static string Montant(double v) => v.ToString("#,0", Fr) + " F";

        private void BoutonActualiser_Click(object sender, RoutedEventArgs e) => Charger();
        private void BoutonNouvelleVente_Click(object sender, RoutedEventArgs e) => _naviguer("Vente");
        private void CarteVentesJour_Click(object sender, RoutedEventArgs e) => _naviguer("Historique");
        private void CarteVentesMois_Click(object sender, RoutedEventArgs e) => _naviguer("RapportCaisse");
        private void CarteCredits_Click(object sender, RoutedEventArgs e) => _naviguer("Credits");
        private void CarteStock_Click(object sender, RoutedEventArgs e) => _naviguer("Produits");
        private void LienAlertes_Click(object sender, RoutedEventArgs e) => _naviguer("Alertes");
        private void LienRelances_Click(object sender, RoutedEventArgs e) => _naviguer("Relances");
    }
}

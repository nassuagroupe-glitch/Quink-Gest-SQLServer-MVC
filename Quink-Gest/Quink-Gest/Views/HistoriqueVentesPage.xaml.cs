using System.Windows;
using System.Windows.Controls;
using QuinkGest.Controllers;

namespace QuinkGest.Views
{
    public partial class HistoriqueVentesPage : UserControl
    {
        private readonly VenteController _controller = new VenteController();

        public HistoriqueVentesPage()
        {
            InitializeComponent();
            var ventes = _controller.HistoriqueDuJour();
            GrilleVentes.ItemsSource = ventes;
            TexteTotal.Text = $"{_controller.TotalVenduAujourdhui():N0} F";
            TexteDetailTotal.Text = $"{ventes.Count} vente(s) enregistrée(s)";
        }
    }
}

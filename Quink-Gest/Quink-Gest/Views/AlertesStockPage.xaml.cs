using System.Windows;
using System.Windows.Controls;
using QuinkGest.Controllers;

namespace QuinkGest.Views
{
    public partial class AlertesStockPage : UserControl
    {
        private readonly ProduitController _controller = new ProduitController();

        public AlertesStockPage()
        {
            InitializeComponent();
            GrilleAlertes.ItemsSource = _controller.ChargerProduitsEnAlerte();
        }
    }
}

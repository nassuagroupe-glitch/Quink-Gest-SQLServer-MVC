using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using QuinkGest.Models.Database;

namespace QuinkGest
{
    /// <summary>
    /// Point d'entrée de l'application : crée la base SQL Server "QuinkGest"
    /// (si absente) et ses tables avant l'affichage de la première fenêtre.
    /// </summary>
    public partial class App : Application
    {
        static App()
        {
            // Les liaisons XAML formatent nombres et dates selon la langue de l'interface
            // (en-US par défaut en WPF) : on aligne sur la culture du poste (ex. « 1 500 F »).
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Base partagée (PC + tablette) : %AppData%\QuinkGest\serveur.txt contient le nom
            // de l'instance SQL Server (ex. « .\SQLEXPRESS »). Sans ce fichier : LocalDB.
            var fichierServeur = System.IO.Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "QuinkGest", "serveur.txt");
            if (System.IO.File.Exists(fichierServeur))
            {
                var serveur = System.IO.File.ReadAllText(fichierServeur).Trim();
                if (serveur.Length > 0) DatabaseHelper.ConfigurerServeurWindows(serveur);
            }

            DatabaseHelper.Initialiser();
        }

        /// <summary>Affiche le texte de Tag comme indicatif tant que le champ est vide.</summary>
        private void TextBox_ActualiserIndicatif(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox)
                AfficherIndicatif(textBox, textBox.Text.Length == 0);
        }

        /// <summary>Affiche le texte de Tag comme indicatif tant que le mot de passe est vide
        /// (Password n'étant pas une propriété de dépendance, ceci ne peut pas passer par un Trigger XAML).</summary>
        private void PasswordBox_ActualiserIndicatif(object sender, RoutedEventArgs e)
        {
            if (sender is PasswordBox passwordBox)
                AfficherIndicatif(passwordBox, passwordBox.Password.Length == 0);
        }

        /// <summary>Montre ou masque le TextBlock « Indicatif » défini dans le modèle du champ (App.xaml).</summary>
        private static void AfficherIndicatif(Control champ, bool vide)
        {
            champ.ApplyTemplate();
            if (champ.Template?.FindName("Indicatif", champ) is UIElement indicatif)
                indicatif.Visibility = vide && champ.Tag is string { Length: > 0 }
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }
    }
}

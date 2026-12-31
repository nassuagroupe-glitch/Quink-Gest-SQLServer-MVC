using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QuinkGest.Licences;

namespace QuinkGest.Generateur;

public partial class MainWindow : Window
{
    private readonly CoffreCles _coffre;
    private readonly Historique _historique;
    private readonly Emetteur _emetteur;
    private DateOnly? _finClient;
    private Vente? _derniere;

    public MainWindow(CoffreCles coffre)
    {
        _coffre = coffre;
        _historique = new Historique(coffre.Dossier);
        _emetteur = new Emetteur(coffre, _historique, TimeProvider.System);
        InitializeComponent();
        foreach (var f in Tarifs.Toutes)
            ChampFormule.Items.Add(new ComboBoxItem { Content = $"{Tarifs.Libelle(f)} : {Tarifs.PrixAffiche(f)}", Tag = f });
        ChampFormule.SelectedIndex = 0;
        ProposerDebut();
        Rafraichir();
    }

    private Formule Choisie => ChampFormule.SelectedItem is ComboBoxItem { Tag: Formule f } ? f : Formule.UnAn;

    private void ProposerDebut() => ChampDebut.SelectedDate = _emetteur.DebutPropose(ChampNumero.Text, _finClient).ToDateTime(TimeOnly.MinValue);

    private void CollerDemande_Click(object sender, RoutedEventArgs e)
    {
        var demande = DemandeLicence.Lire(Clipboard.ContainsText() ? Clipboard.GetText() : "");
        if (demande.Numero is null)
        {
            Afficher("Aucun numéro QG-XXXX-XXXX dans le texte copié. Copiez d'abord le message du client.", erreur: true);
            return;
        }
        ChampNumero.Text = demande.Numero;
        ChampMagasin.Text = demande.Magasin ?? _historique.DerniereDe(demande.Numero)?.Magasin ?? "";
        _finClient = demande.Fin;
        ProposerDebut();
        Afficher("Demande lue. Vérifiez le nom du magasin et choisissez la formule.", erreur: false);
    }

    private void ChampNumero_LostFocus(object sender, RoutedEventArgs e)
    {
        if (NumeroMagasin.Normaliser(ChampNumero.Text) is not { } numero || numero == ChampNumero.Text) return;
        ChampNumero.Text = numero;
        _finClient = null; // numéro saisi à la main : la fin du message précédent ne s'applique plus
        if (ChampMagasin.Text.Length == 0) ChampMagasin.Text = _historique.DerniereDe(numero)?.Magasin ?? "";
        ProposerDebut();
    }

    private void Periode_Changee(object sender, SelectionChangedEventArgs e)
    {
        if (TexteFin is null || ChampDebut is null) return;
        ChampDebut.IsEnabled = Choisie != Formule.AVie;
        TexteFin.Text = ChampDebut.SelectedDate is not { } d ? "Choisissez une date de début."
            : Tarifs.DernierJour(Choisie, DateOnly.FromDateTime(d)) is { } fin ? $"Dernier jour couvert : {EtatLicence.Texte(fin)}"
            : "Sans date de fin";
    }

    private void Creer_Click(object sender, RoutedEventArgs e)
    {
        if (ChampDebut.SelectedDate is not { } debut)
        {
            Afficher("Choisissez une date de début.", erreur: true);
            return;
        }
        Emettre(() => _emetteur.Emettre(ChampNumero.Text, ChampMagasin.Text, Choisie, DateOnly.FromDateTime(debut)));
        _finClient = null;
    }

    private void Reemettre_Click(object sender, RoutedEventArgs e)
    {
        if (Grille.SelectedItem is Vente v) Emettre(() => _emetteur.Reemettre(v));
    }

    private void Emettre(Func<Vente> action)
    {
        try
        {
            _derniere = action();
            ChampCode.Text = _derniere.Code;
            BoutonCopier.IsEnabled = true;
            Afficher($"Code créé pour « {_derniere.Magasin} » ({_derniere.FormuleTexte}, {_derniere.PrixTexte}).", erreur: false);
            Rafraichir();
        }
        catch (Exception ex)
        {
            _derniere = null;
            ChampCode.Text = "";
            BoutonCopier.IsEnabled = false;
            Afficher(ex.Message, erreur: true);
        }
    }

    private void CopierReponse_Click(object sender, RoutedEventArgs e) => Copier(_derniere);
    private void Recopier_Click(object sender, RoutedEventArgs e) => Copier(Grille.SelectedItem as Vente);

    private void Copier(Vente? v)
    {
        if (v is null) return;
        try
        {
            Clipboard.SetText(Emetteur.Reponse(v));
            Afficher($"Réponse pour « {v.Magasin} » copiée : collez-la dans WhatsApp.", erreur: false);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            Afficher("Le presse-papiers est occupé par une autre application. Réessayez.", erreur: true);
        }
    }

    private void Recherche_Changee(object sender, TextChangedEventArgs e) => Rafraichir();

    private void Rafraichir()
    {
        var q = ChampRecherche.Text.Trim();
        var ventes = _historique.Recentes.ToList();
        Grille.ItemsSource = ventes.Where(v => q.Length == 0
            || v.Magasin.Contains(q, StringComparison.CurrentCultureIgnoreCase) || v.Numero.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        TexteTotal.Text = $"{ventes.Count} code(s), {Tarifs.Montant(ventes.Sum(v => v.Prix))}";
    }

    private void Grille_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        BoutonRecopier.IsEnabled = BoutonReemettre.IsEnabled = Grille.SelectedItem is Vente;

    private void Sauvegarder_Click(object sender, RoutedEventArgs e)
    {
        var choix = new Microsoft.Win32.OpenFolderDialog { Title = "Où copier la clé et l'historique ? (clé USB conseillée)" };
        if (choix.ShowDialog(this) != true) return;
        try { MessageBox.Show(this, $"Sauvegarde créée :\n{_coffre.Sauvegarder(choix.FolderName)}", Title, MessageBoxButton.OK, MessageBoxImage.Information); }
        catch (Exception ex) { MessageBox.Show(this, $"Sauvegarde impossible : {ex.Message}", Title, MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Afficher(string texte, bool erreur)
    {
        TexteMessage.Text = texte;
        TexteMessage.Foreground = erreur ? Brushes.Firebrick : Brushes.DarkGreen;
    }
}

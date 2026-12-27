using System.Collections;
using Microsoft.Maui.Controls.Shapes;

namespace QuinkGest.Tablette.Ui;

/// <summary>Place d'une colonne dans la ligne compacte du téléphone.</summary>
public enum Mobile
{
    /// <summary>Deuxième ligne, valeur seule.</summary>
    Detail,
    /// <summary>Deuxième ligne, précédée du titre de la colonne (« Stock : 12 »).</summary>
    DetailTitre,
    /// <summary>Première ligne, à gauche.</summary>
    Titre,
    /// <summary>Première ligne, à droite.</summary>
    Valeur
}

/// <summary>Colonne d'un tableau : titre, largeur et texte affiché pour chaque ligne.</summary>
public sealed class Colonne
{
    public Colonne(string titre, GridLength largeur, Func<object, string> valeur)
    {
        Titre = titre;
        Largeur = largeur;
        Valeur = valeur;
    }

    public string Titre { get; }
    public GridLength Largeur { get; }
    public Func<object, string> Valeur { get; }
    public bool Gras { get; init; }
    public Color? Couleur { get; init; }
    public Mobile Mobile { get; init; }

    public static Colonne De<T>(string titre, GridLength largeur, Func<T, string> valeur, bool gras = false, Color? couleur = null,
        Mobile mobile = Mobile.Detail) =>
        new(titre, largeur, o => o is T t ? valeur(t) : "") { Gras = gras, Couleur = couleur, Mobile = mobile };
}

/// <summary>
/// Tableau de données (équivalent du DataGrid du PC) : en-tête fixe, lignes séparées
/// par un filet, ligne sélectionnée surlignée en bleu clair. Sur téléphone, chaque ligne
/// tient sur deux niveaux (titre et valeur, puis détails) au lieu de plusieurs colonnes.
/// </summary>
public class Tableau : Border
{
    private readonly CollectionView _lignes;
    private readonly Label _vide;

    public event EventHandler<object?>? SelectionChangee;

    public Tableau(IReadOnlyList<Colonne> colonnes, bool selectionnable = false, string messageVide = "Aucune donnée")
    {
        BackgroundColor = Couleurs.Surface;
        Stroke = Couleurs.Bordure;
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 12 };
        Padding = 0;

        var entete = LigneGrille(colonnes);
        entete.IsVisible = !Ecran.Telephone;
        entete.HeightRequest = 44;
        for (var i = 0; i < colonnes.Count; i++)
        {
            var l = U.Texte(colonnes[i].Titre, 12, Couleurs.Texte, true);
            l.VerticalOptions = LayoutOptions.Center;
            l.Margin = new Thickness(14, 0);
            entete.Add(l, i);
        }
        var filetEntete = new BoxView { Color = Couleurs.Bordure, HeightRequest = 1, VerticalOptions = LayoutOptions.End };
        entete.Add(filetEntete, 0);
        Grid.SetColumnSpan(filetEntete, colonnes.Count);

        _vide = U.Texte(messageVide, 13, Couleurs.TexteSecondaire);
        _vide.HorizontalOptions = LayoutOptions.Center;
        _vide.Margin = new Thickness(0, 28);

        _lignes = new CollectionView
        {
            SelectionMode = selectionnable ? SelectionMode.Single : SelectionMode.None,
            EmptyView = _vide,
            ItemTemplate = new DataTemplate(() =>
            {
                var ligne = Ecran.Telephone ? LigneCompacte(colonnes) : LigneGrille(colonnes);
                if (!Ecran.Telephone) ligne.HeightRequest = 46;
                for (var i = 0; !Ecran.Telephone && i < colonnes.Count; i++)
                {
                    var c = colonnes[i];
                    var cellule = U.Texte("", 13, c.Couleur ?? Couleurs.Texte, c.Gras);
                    cellule.VerticalOptions = LayoutOptions.Center;
                    cellule.Margin = new Thickness(14, 0);
                    cellule.LineBreakMode = LineBreakMode.TailTruncation;
                    cellule.MaxLines = 1;
                    cellule.BindingContextChanged += (_, _) =>
                        cellule.Text = cellule.BindingContext is { } o ? c.Valeur(o) : "";
                    ligne.Add(cellule, i);
                }
                var filet = new BoxView { Color = Couleurs.Bordure, HeightRequest = 1, VerticalOptions = LayoutOptions.End, Opacity = 0.7 };
                if (Ecran.Telephone)
                {
                    filet.Margin = new Thickness(-12, 0, -12, -7);
                    ligne.Add(filet, 0, 1);
                    Grid.SetColumnSpan(filet, 2);
                }
                else
                {
                    ligne.Add(filet, 0);
                    Grid.SetColumnSpan(filet, colonnes.Count);
                }

                VisualStateManager.SetVisualStateGroups(ligne, new VisualStateGroupList
                {
                    new VisualStateGroup
                    {
                        Name = "CommonStates",
                        States =
                        {
                            new VisualState { Name = "Normal", Setters = { new Setter { Property = BackgroundColorProperty, Value = Couleurs.Surface } } },
                            new VisualState { Name = "Selected", Setters = { new Setter { Property = BackgroundColorProperty, Value = Couleurs.PrimaireSelection } } }
                        }
                    }
                });
                return ligne;
            })
        };
        _lignes.SelectionChanged += (_, e) => SelectionChangee?.Invoke(this, e.CurrentSelection.FirstOrDefault());

        var grille = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        grille.Add(entete, 0, 0);
        grille.Add(_lignes, 0, 1);
        Content = grille;
    }

    private static Grid LigneCompacte(IReadOnlyList<Colonne> colonnes)
    {
        var g = new Grid
        {
            BackgroundColor = Couleurs.Surface, Padding = new Thickness(12, 7), ColumnSpacing = 10, RowSpacing = 2, MinimumHeightRequest = 48,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }
        };
        var titre = colonnes.FirstOrDefault(c => c.Mobile == Mobile.Titre) ?? colonnes[0];
        var valeur = colonnes.FirstOrDefault(c => c.Mobile == Mobile.Valeur);
        var details = colonnes.Where(c => c != titre && c != valeur).ToList();

        var texteTitre = U.Texte("", 13.5, titre.Couleur ?? Couleurs.Texte, true);
        texteTitre.LineBreakMode = LineBreakMode.TailTruncation;
        var texteValeur = U.Texte("", 13.5, valeur?.Couleur ?? Couleurs.Texte, true);
        var texteDetails = U.Texte("", 12, Couleurs.TexteSecondaire);
        texteDetails.MaxLines = 2;
        texteDetails.LineBreakMode = LineBreakMode.WordWrap;
        g.Add(texteTitre, 0, 0);
        g.Add(texteValeur, 1, 0);
        g.Add(texteDetails, 0, 1);
        Grid.SetColumnSpan(texteDetails, 2);

        g.BindingContextChanged += (_, _) =>
        {
            if (g.BindingContext is not { } o) return;
            texteTitre.Text = titre.Valeur(o);
            texteValeur.Text = valeur?.Valeur(o) ?? "";
            texteDetails.Text = string.Join("  ·  ", details
                .Select(c => (c, texte: c.Valeur(o)))
                .Where(t => !string.IsNullOrWhiteSpace(t.texte))
                .Select(t => t.c.Mobile == Mobile.DetailTitre ? $"{t.c.Titre} : {t.texte}" : t.texte)
                .Select(t => t.Length <= 28 ? t.Replace(' ', '\u00A0') : t)); // retour à la ligne entre deux détails
        };
        return g;
    }

    private static Grid LigneGrille(IReadOnlyList<Colonne> colonnes)
    {
        var g = new Grid { BackgroundColor = Couleurs.Surface };
        foreach (var c in colonnes) g.ColumnDefinitions.Add(new ColumnDefinition(c.Largeur));
        return g;
    }

    public IEnumerable? Source
    {
        get => _lignes.ItemsSource;
        set => _lignes.ItemsSource = value;
    }

    public object? Selection
    {
        get => _lignes.SelectedItem;
        set => _lignes.SelectedItem = value;
    }

    public string MessageVide
    {
        set => _vide.Text = value;
    }
}

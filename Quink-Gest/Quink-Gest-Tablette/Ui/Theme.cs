using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace QuinkGest.Tablette.Ui;

/// <summary>Palette identique à Themes/Theme.xaml de l'application PC.</summary>
public static class Couleurs
{
    public static readonly Color Primaire = Color.FromArgb("#2563EB");
    public static readonly Color PrimaireSurvol = Color.FromArgb("#1D4ED8");
    public static readonly Color PrimaireDoux = Color.FromArgb("#EFF4FF");
    public static readonly Color PrimaireSelection = Color.FromArgb("#DBE7FE");
    public static readonly Color Fond = Color.FromArgb("#F3F5F9");
    public static readonly Color Surface = Colors.White;
    public static readonly Color SurfaceAlternee = Color.FromArgb("#F8FAFC");
    public static readonly Color Survol = Color.FromArgb("#F1F5F9");
    public static readonly Color Bordure = Color.FromArgb("#E2E8F0");
    public static readonly Color BordureForte = Color.FromArgb("#CBD5E1");
    public static readonly Color Texte = Color.FromArgb("#0F172A");
    public static readonly Color TexteSecondaire = Color.FromArgb("#475569");
    public static readonly Color TexteDiscret = Color.FromArgb("#94A3B8");
    public static readonly Color Marine = Color.FromArgb("#0F172A");
    public static readonly Color MarineSurvol = Color.FromArgb("#1E293B");
    public static readonly Color Danger = Color.FromArgb("#DC2626");
    public static readonly Color DangerDoux = Color.FromArgb("#FEF2F2");
    public static readonly Color DangerBordure = Color.FromArgb("#FECACA");
    public static readonly Color Succes = Color.FromArgb("#16A34A");
    public static readonly Color SuccesDoux = Color.FromArgb("#F0FDF4");
    public static readonly Color Avertissement = Color.FromArgb("#D97706");
    public static readonly Color AvertissementDoux = Color.FromArgb("#FFFBEB");
}

/// <summary>Formats communs (culture française, comme sur le PC).</summary>
public static class Format
{
    public static readonly CultureInfo Fr = new("fr-FR");

    // Espace insécable classique (U+00A0) plutôt que l'espace fine, présente dans toutes les polices.
    private static string Espaces(string s) => s.Replace(' ', ' ');

    public static string Montant(double v) => Espaces(v.ToString("#,0.##", Fr)) + " F";
    public static string Nombre(double v) => Espaces(v.ToString("#,0.##", Fr));

    /// <summary>Lit un nombre saisi au clavier (virgule ou point acceptés).</summary>
    public static double Lire(string? texte, double parDefaut = 0) =>
        double.TryParse((texte ?? "").Replace(" ", "").Replace(" ", "").Replace(" ", "").Replace(',', '.'),
            NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : parDefaut;
}

/// <summary>Fabriques des éléments d'interface (équivalents des styles WPF du PC).</summary>
public static class U
{
    public const string PoliceGrasse = "sans-serif-medium";

    public static Label Texte(string texte, double taille = 13, Color? couleur = null, bool gras = false) => new()
    {
        Text = texte,
        FontSize = Ecran.Police(taille),
        TextColor = couleur ?? Couleurs.Texte,
        FontFamily = gras ? PoliceGrasse : null
    };

    public static Label TitrePage(string t) => Texte(t, 22, Couleurs.Texte, true);
    public static Label SousTitrePage(string t)
    {
        var l = Texte(t, 13, Couleurs.TexteSecondaire);
        l.Margin = new Thickness(0, 4, 0, 0);
        return l;
    }
    public static Label Libelle(string t)
    {
        var l = Texte(t, 12, Couleurs.TexteSecondaire, true);
        l.Margin = new Thickness(0, 0, 0, 6);
        return l;
    }
    public static Label TitreSection(string t) => Texte(t, 14, Couleurs.Texte, true);
    public static Label KpiLibelle(string t) => Texte(t, 12, Couleurs.TexteSecondaire, true);
    public static Label KpiValeur(string t = "")
    {
        var l = Texte(t, 24, Couleurs.Texte, true);
        l.Margin = new Thickness(0, 6, 0, 0);
        return l;
    }
    public static Label KpiDetail(string t = "")
    {
        var l = Texte(t, 12, Couleurs.TexteDiscret);
        l.Margin = new Thickness(0, 4, 0, 0);
        return l;
    }

    /// <summary>En-tête de page : titre + sous-titre.</summary>
    public static VerticalStackLayout EntetePage(string titre, string sousTitre) => new()
    {
        Children = { TitrePage(titre), SousTitrePage(sousTitre) }
    };

    /// <summary>Carte blanche arrondie (style « Carte »).</summary>
    public static Border Carte(View? contenu = null, Thickness? padding = null) => new()
    {
        BackgroundColor = Couleurs.Surface,
        Stroke = Couleurs.Bordure,
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 12 },
        Padding = padding ?? Ecran.Selon(new Thickness(20, 16), new Thickness(12, 10)),
        Content = contenu
    };

    /// <summary>Carte indicateur avec barre d'accent colorée à gauche (Crédits, Dépenses, Rapport…).</summary>
    public static Border CarteKpi(string libelle, Color accent, Label valeur, Label? detail = null,
        Color? fond = null, Color? couleurLibelle = null)
    {
        var pile = new VerticalStackLayout { Children = { KpiLibelle(libelle), valeur } };
        if (couleurLibelle != null) ((Label)pile.Children[0]).TextColor = couleurLibelle;
        if (detail != null) pile.Children.Add(detail);
        var grille = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(4), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 14
        };
        grille.Add(new BoxView { Color = accent, CornerRadius = 2, Margin = new Thickness(0, 2) }, 0);
        grille.Add(pile, 1);
        var carte = Carte(grille);
        if (fond != null) { carte.BackgroundColor = fond; carte.Stroke = fond; }
        return carte;
    }

    // ───────────── Boutons ─────────────

    private static Button BoutonBase(string texte, EventHandler? clic)
    {
        var b = new Button
        {
            Text = texte,
            FontSize = Ecran.Police(13),
            FontFamily = PoliceGrasse,
            CornerRadius = 8,
            Padding = Ecran.Selon(new Thickness(16, 8), new Thickness(8, 4)),
            MinimumHeightRequest = Ecran.Selon(40, 38),
            BorderWidth = 1
        };
        if (clic != null) b.Clicked += clic;
        // Bouton désactivé : estompé, comme sur le PC.
        b.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Button.IsEnabled)) b.Opacity = b.IsEnabled ? 1 : 0.45;
        };
        return b;
    }

    public static Button Bouton(string texte, EventHandler? clic = null)
    {
        var b = BoutonBase(texte, clic);
        b.BackgroundColor = Couleurs.Primaire;
        b.BorderColor = Couleurs.Primaire;
        b.TextColor = Colors.White;
        return b;
    }

    public static Button BoutonSecondaire(string texte, EventHandler? clic = null)
    {
        var b = BoutonBase(texte, clic);
        b.BackgroundColor = Couleurs.Surface;
        b.BorderColor = Couleurs.BordureForte;
        b.TextColor = Couleurs.Texte;
        return b;
    }

    public static Button BoutonDanger(string texte, EventHandler? clic = null)
    {
        var b = BoutonBase(texte, clic);
        b.BackgroundColor = Couleurs.Surface;
        b.BorderColor = Couleurs.DangerBordure;
        b.TextColor = Couleurs.Danger;
        return b;
    }

    /// <summary>Bouton sur fond marine (bandeau, menu latéral).</summary>
    public static Button BoutonBarre(string texte, EventHandler? clic = null)
    {
        var b = BoutonBase(texte, clic);
        b.BackgroundColor = Colors.Transparent;
        b.BorderColor = Color.FromArgb("#334155");
        b.TextColor = Color.FromArgb("#E2E8F0");
        b.FontFamily = null;
        return b;
    }

    /// <summary>Lien textuel bleu (« Voir les alertes », « Historique »…).</summary>
    public static Button BoutonLien(string texte, EventHandler? clic = null)
    {
        var b = BoutonBase(texte, clic);
        b.BackgroundColor = Colors.Transparent;
        b.BorderWidth = 0;
        b.TextColor = Couleurs.Primaire;
        b.FontSize = Ecran.Police(12);
        b.Padding = new Thickness(8, 4);
        b.MinimumHeightRequest = 30;
        b.VerticalOptions = LayoutOptions.Start;
        return b;
    }

    /// <summary>Rangée qui passe à la ligne (équivalent du WrapPanel WPF).</summary>
    public static Layout Rangee(params View[] elements)
    {
        if (Ecran.Telephone) return RangeeCompacte(elements);
        var f = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center };
        foreach (var e in elements)
        {
            e.Margin = new Thickness(4);
            f.Children.Add(e);
        }
        return f;
    }

    /// <summary>Téléphone : champs sur deux colonnes, puis les boutons sur une même ligne.</summary>
    private static Grid RangeeCompacte(View[] elements)
    {
        const int demi = 6; // 12 colonnes : 2 champs, ou 1 à 4 boutons par ligne
        var g = new Grid { ColumnSpacing = 0, RowSpacing = 0 };
        for (var i = 0; i < 2 * demi; i++) g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        // Petit libellé au-dessus du champ : l'indicatif disparaît dès que le champ est rempli.
        static View AvecLibelle(View champ)
        {
            var titre = champ switch { ChampTexte t => t.Entree.Placeholder, ChampListe l => l.Liste.Title, _ => null };
            if (titre == null) return champ;
            champ.WidthRequest = -1;
            var libelle = U.Texte(titre, 11, Couleurs.TexteSecondaire);
            libelle.Margin = new Thickness(2, 0, 0, 2);
            return new VerticalStackLayout { Children = { libelle, champ } };
        }

        void Placer(View v, int ligne, int colonne, int largeur)
        {
            while (g.RowDefinitions.Count <= ligne) g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            v.WidthRequest = -1;
            v.Margin = new Thickness(3);
            g.Add(v, colonne, ligne);
            Grid.SetColumnSpan(v, largeur);
        }

        var champs = elements.Where(e => e is not Button).ToList();
        var boutons = elements.OfType<Button>().ToList();
        for (var i = 0; i < champs.Count; i++)
        {
            var seul = i == champs.Count - 1 && i % 2 == 0;
            Placer(AvecLibelle(champs[i]), i / 2, i % 2 * demi, seul ? 2 * demi : demi);
        }
        var ligneBoutons = (champs.Count + 1) / 2;
        for (var i = 0; i < boutons.Count; i++)
        {
            var largeur = 2 * demi / boutons.Count;
            if (boutons.Count > 2) boutons[i].Padding = new Thickness(2, 4);
            Placer(boutons[i], ligneBoutons, i * largeur, largeur);
        }
        return g;
    }

    /// <summary>Carte titrée (équivalent du GroupBox WPF).</summary>
    public static Border Groupe(Label titre, View contenu)
    {
        titre.Margin = new Thickness(4, 0, 0, 8);
        return Carte(new VerticalStackLayout { Children = { titre, contenu } }, Ecran.Selon(new Thickness(16, 14, 16, 12), new Thickness(10, 10)));
    }

    public static Border Groupe(string titre, View contenu) => Groupe(TitreSection(titre), contenu);
}

/// <summary>Champ texte arrondi avec indicatif (TextBox du PC).</summary>
public class ChampTexte : Border
{
    public Entry Entree { get; }

    public ChampTexte(string indicatif, double largeur = -1, bool numerique = false, bool motDePasse = false)
    {
        Entree = new Entry
        {
            Placeholder = indicatif,
            PlaceholderColor = Couleurs.TexteDiscret,
            TextColor = Couleurs.Texte,
            FontSize = Ecran.Police(13),
            IsPassword = motDePasse,
            Keyboard = numerique ? Keyboard.Numeric : Keyboard.Text,
            BackgroundColor = Colors.Transparent,
            VerticalOptions = LayoutOptions.Center
        };
        BackgroundColor = Couleurs.Surface;
        Stroke = Couleurs.BordureForte;
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 8 };
        Padding = new Thickness(8, 0);
        HeightRequest = Ecran.Selon(42, 38);
        if (largeur > 0) WidthRequest = largeur;
        Content = Entree;
        Entree.Focused += (_, _) => Stroke = Couleurs.Primaire;
        Entree.Unfocused += (_, _) => Stroke = Couleurs.BordureForte;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsEnabled))
            {
                Entree.IsEnabled = IsEnabled;
                BackgroundColor = IsEnabled ? Couleurs.Surface : Couleurs.SurfaceAlternee;
            }
        };
    }

    public string Text
    {
        get => Entree.Text ?? "";
        set
        {
            Entree.Text = value;
            // Champ étroit : montrer le début du texte plutôt que la fin.
            if (Ecran.Telephone && !Entree.IsFocused) Entree.CursorPosition = 0;
        }
    }

    public void Clear() => Entree.Text = "";
}

/// <summary>Liste déroulante arrondie (ComboBox du PC).</summary>
public class ChampListe : Border
{
    public Picker Liste { get; }

    public ChampListe(string titre, double largeur = -1)
    {
        Liste = new Picker
        {
            Title = titre,
            TitleColor = Couleurs.TexteDiscret,
            TextColor = Couleurs.Texte,
            FontSize = Ecran.Police(13),
            BackgroundColor = Colors.Transparent,
            VerticalOptions = LayoutOptions.Center
        };
        var chevron = new Label
        {
            Text = "⌄", FontSize = 18, TextColor = Couleurs.TexteSecondaire,
            VerticalOptions = LayoutOptions.Center, Margin = new Thickness(0, -8, 6, 0), InputTransparent = true
        };
        var grille = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grille.Add(Liste, 0);
        grille.Add(chevron, 1);
        BackgroundColor = Couleurs.Surface;
        Stroke = Couleurs.BordureForte;
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 8 };
        Padding = new Thickness(8, 0, 4, 0);
        HeightRequest = Ecran.Selon(42, 38);
        if (largeur > 0) WidthRequest = largeur;
        Content = grille;
        var toucher = new TapGestureRecognizer();
        toucher.Tapped += (_, _) => Liste.Focus();
        GestureRecognizers.Add(toucher);
    }

    public object? Selection
    {
        get => Liste.SelectedItem;
        set => Liste.SelectedItem = value;
    }
}

using Microsoft.Maui.Controls.Shapes;

namespace QuinkGest.Tablette.Ui;

/// <summary>
/// Carte titrée contenant un formulaire. Sur téléphone, elle est repliée par défaut pour laisser
/// la hauteur au tableau : toucher le titre l'ouvre. Sur tablette, elle est toujours ouverte.
/// </summary>
public class GroupeRepliable : Border
{
    private readonly View _contenu;
    private readonly Label _chevron = U.Texte("+", 24, Couleurs.Primaire, true);

    public event Action? Ouverture;

    public GroupeRepliable(string titre, View contenu) : this(U.TitreSection(titre), contenu) { }

    public GroupeRepliable(Label titre, View contenu)
    {
        _contenu = contenu;
        BackgroundColor = Couleurs.Surface;
        Stroke = Couleurs.Bordure;
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 12 };

        if (!Ecran.Telephone)
        {
            Padding = new Thickness(16, 14, 16, 12);
            titre.Margin = new Thickness(4, 0, 0, 8);
            Content = new VerticalStackLayout { Children = { titre, contenu } };
            return;
        }

        Padding = new Thickness(8, 0);
        titre.LineBreakMode = LineBreakMode.TailTruncation;
        titre.VerticalOptions = _chevron.VerticalOptions = LayoutOptions.Center;
        var entete = new Grid
        {
            HeightRequest = 42, Padding = new Thickness(4, 0), BackgroundColor = Colors.Transparent,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        entete.Add(titre, 0);
        entete.Add(_chevron, 1);
        var toucher = new TapGestureRecognizer();
        toucher.Tapped += (_, _) => { if (_contenu.IsVisible) Replier(); else Ouvrir(); };
        entete.GestureRecognizers.Add(toucher);

        contenu.IsVisible = false;
        contenu.Margin = new Thickness(0, 0, 0, 8);
        Content = new VerticalStackLayout { Children = { entete, contenu } };
    }

    public void Ouvrir()
    {
        if (_contenu.IsVisible) return;
        Ouverture?.Invoke();
        _contenu.IsVisible = true;
        _chevron.Text = "−";
    }

    public void Replier()
    {
        if (!Ecran.Telephone) return;
        _contenu.IsVisible = false;
        _chevron.Text = "+";
    }
}

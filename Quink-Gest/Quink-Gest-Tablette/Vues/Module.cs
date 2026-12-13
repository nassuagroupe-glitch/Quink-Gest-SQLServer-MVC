using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Vues;

/// <summary>Mise en page commune des modules (marges, en-tête, rangées), comme les pages du PC.</summary>
internal static class Module
{
    /// <summary>En-tête de page, avec une carte indicateur facultative à droite.</summary>
    public static View Entete(string titre, string sousTitre, View? droite = null)
    {
        var g = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 16, Margin = new Thickness(0, 0, 0, 6)
        };
        var textes = U.EntetePage(titre, sousTitre);
        textes.VerticalOptions = LayoutOptions.Center;
        g.Add(textes, 0);
        if (droite != null)
        {
            droite.MinimumWidthRequest = 240;
            g.Add(droite, 1);
        }
        return g;
    }

    /// <summary>
    /// Empile les rangées ; celles marquées « remplit » se partagent la hauteur restante
    /// (tableaux), les autres prennent leur taille naturelle (formulaires).
    /// </summary>
    public static Grid Disposition(params (View vue, bool remplit)[] rangees)
    {
        var g = new Grid { Padding = new Thickness(28, 24, 28, 28), RowSpacing = 14 };
        for (var i = 0; i < rangees.Length; i++)
        {
            g.RowDefinitions.Add(new RowDefinition(rangees[i].remplit ? GridLength.Star : GridLength.Auto));
            g.Add(rangees[i].vue, 0, i);
        }
        return g;
    }

    public static (View, bool) Fixe(View v) => (v, false);
    public static (View, bool) Remplit(View v) => (v, true);
}

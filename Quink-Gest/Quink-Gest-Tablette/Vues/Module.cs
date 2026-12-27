using QuinkGest.Tablette.Ui;

namespace QuinkGest.Tablette.Vues;

/// <summary>Mise en page commune des modules (marges, en-tête, rangées), comme les pages du PC.</summary>
internal static class Module
{
    /// <summary>En-tête de page, avec une carte indicateur facultative à droite.</summary>
    public static View Entete(string titre, string sousTitre, View? droite = null)
    {
        if (Ecran.Telephone)
        {
            // Le titre est déjà dans la barre du haut.
            var pile = new VerticalStackLayout { Spacing = 8, Children = { U.Texte(sousTitre, 13, Couleurs.TexteSecondaire) } };
            if (droite != null) pile.Children.Add(droite);
            return pile;
        }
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

    public static Thickness Marges => Ecran.Selon(new Thickness(28, 24, 28, 28), new Thickness(12, 10, 12, 12));

    /// <summary>
    /// Empile les rangées ; celles marquées « remplit » se partagent la hauteur restante
    /// (tableaux), les autres prennent leur taille naturelle (formulaires).
    /// </summary>
    public static Grid Disposition(params (View vue, bool remplit)[] rangees)
    {
        var g = new Grid { Padding = Marges, RowSpacing = Ecran.Selon(14, 8) };
        for (var i = 0; i < rangees.Length; i++)
        {
            g.RowDefinitions.Add(new RowDefinition(rangees[i].remplit ? GridLength.Star : GridLength.Auto));
            g.Add(rangees[i].vue, 0, i);
        }
        // Téléphone : un seul formulaire ouvert à la fois, pour garder le tableau visible.
        var groupes = rangees.Select(r => r.vue).OfType<GroupeRepliable>().ToList();
        foreach (var groupe in groupes)
            groupe.Ouverture += () => groupes.Where(a => a != groupe).ToList().ForEach(a => a.Replier());
        return g;
    }

    public static (View, bool) Fixe(View v) => (v, false);
    public static (View, bool) Remplit(View v) => (v, true);
}

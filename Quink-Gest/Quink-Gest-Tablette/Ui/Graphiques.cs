using Microsoft.Maui.Controls.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Tablette.Ui;

/// <summary>Couleurs et formats des graphiques (mêmes règles que sur le PC).</summary>
internal static class Charte
{
    public static readonly Color Serie = Color.FromArgb("#2563EB");
    public static readonly Color SerieActive = Color.FromArgb("#1D4ED8");
    public static readonly Color Piste = Color.FromArgb("#EEF2F7");
    public static readonly Color Grille = Color.FromArgb("#EEF2F6");
    public static readonly Color LigneBase = Color.FromArgb("#CBD5E1");
    public static readonly Color Encre = Color.FromArgb("#0F172A");
    public static readonly Color EncreSecondaire = Color.FromArgb("#64748B");

    // Palette d'états, toujours accompagnée d'une icône et d'un libellé
    public static readonly Color Bon = Color.FromArgb("#0AAC23");
    public static readonly Color Attention = Color.FromArgb("#FBB315");
    public static readonly Color Critique = Color.FromArgb("#DC3C3D");

    public static string Compact(double v)
    {
        if (Math.Abs(v) >= 1_000_000) return (v / 1_000_000).ToString("0.#", Format.Fr) + " M";
        if (Math.Abs(v) >= 10_000) return (v / 1_000).ToString("0.#", Format.Fr) + " k";
        return Format.Nombre(v);
    }

    public static (double max, double pas) EchelleRonde(double valeurMax, int intervalles = 4)
    {
        if (valeurMax <= 0) return (intervalles, 1);
        var brut = valeurMax / intervalles;
        var puissance = Math.Pow(10, Math.Floor(Math.Log10(brut)));
        var pas = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * puissance).First(p => p >= brut);
        return (pas * intervalles, pas);
    }
}

/// <summary>
/// Histogramme du chiffre d'affaires quotidien : colonnes ≤ 24 px arrondies côté valeur,
/// grille discrète, valeur sur le jour courant et le meilleur jour ; toucher une colonne affiche son détail.
/// </summary>
public class GraphiqueColonnes : GraphicsView, IDrawable
{
    private IReadOnlyList<PointJour> _points = Array.Empty<PointJour>();
    private int _indexActif = -1;
    private const float MargeGauche = 52, MargeBas = 26, MargeHaut = 24, MargeDroite = 4;

    public GraphiqueColonnes()
    {
        Drawable = this;
        StartInteraction += (_, e) =>
        {
            var p = e.Touches.FirstOrDefault();
            var creneau = ((float)Width - MargeGauche - MargeDroite) / Math.Max(1, _points.Count);
            var i = (int)Math.Floor((p.X - MargeGauche) / creneau);
            _indexActif = i >= 0 && i < _points.Count && i != _indexActif ? i : -1;
            Invalidate();
        };
    }

    public void Afficher(IReadOnlyList<PointJour> points)
    {
        _points = points;
        _indexActif = -1;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF zone)
    {
        if (_points.Count == 0 || zone.Width < 50 || zone.Height < 50) return;

        var largeurZone = zone.Width - MargeGauche - MargeDroite;
        var hauteurZone = zone.Height - MargeBas - MargeHaut;
        var (max, pas) = Charte.EchelleRonde(_points.Max(p => p.Total));
        canvas.FontSize = 11;

        for (var v = 0.0; v <= max + pas / 2; v += pas)
        {
            var y = MargeHaut + hauteurZone - (float)(v / max) * hauteurZone;
            canvas.StrokeColor = v == 0 ? Charte.LigneBase : Charte.Grille;
            canvas.StrokeSize = 1;
            canvas.DrawLine(MargeGauche, y, MargeGauche + largeurZone, y);
            canvas.FontColor = Charte.EncreSecondaire;
            canvas.DrawString(Charte.Compact(v), 0, y - 8, MargeGauche - 10, 16, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        var creneau = largeurZone / _points.Count;
        var largeurColonne = Math.Min(24, creneau * 0.6f);
        var indexMax = _points.Select((p, i) => (p, i)).OrderByDescending(t => t.p.Total).First().i;

        for (var i = 0; i < _points.Count; i++)
        {
            var p = _points[i];
            var x = MargeGauche + i * creneau + (creneau - largeurColonne) / 2;
            var hauteur = max > 0 ? (float)(p.Total / max) * hauteurZone : 0;
            var yHaut = MargeHaut + hauteurZone - hauteur;

            if (hauteur > 0.5f)
            {
                var r = Math.Min(4, Math.Min(largeurColonne / 2, hauteur));
                canvas.FillColor = i == _indexActif ? Charte.SerieActive : Charte.Serie;
                canvas.FillRoundedRectangle(x, yHaut, largeurColonne, hauteur, r, r, 0, 0);
            }

            var estAujourdhui = i == _points.Count - 1;
            // Colonnes serrées (téléphone) : une date sur deux ou trois, centrée sous sa colonne.
            var etape = creneau >= 40 ? 1 : creneau >= 19 ? 2 : 3;
            if ((_points.Count - 1 - i) % etape == 0)
            {
                canvas.FontColor = estAujourdhui ? Charte.Encre : Charte.EncreSecondaire;
                canvas.Font = estAujourdhui ? Microsoft.Maui.Graphics.Font.DefaultBold : Microsoft.Maui.Graphics.Font.Default;
                canvas.DrawString(estAujourdhui ? "Auj." : p.Jour.ToString("dd/MM", Format.Fr),
                    MargeGauche + i * creneau - (etape - 1) * creneau / 2, MargeHaut + hauteurZone + 4, creneau * etape, 18,
                    HorizontalAlignment.Center, VerticalAlignment.Center);
                canvas.Font = Microsoft.Maui.Graphics.Font.Default;
            }

            if ((estAujourdhui || i == indexMax) && p.Total > 0)
            {
                canvas.FontColor = Charte.Encre;
                canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                var l = Math.Max(creneau, 60);
                canvas.DrawString(Charte.Compact(p.Total), MargeGauche + i * creneau + creneau / 2 - l / 2, yHaut - 20, l, 16,
                    HorizontalAlignment.Center, VerticalAlignment.Center);
                canvas.Font = Microsoft.Maui.Graphics.Font.Default;
            }
        }

        // Infobulle du jour touché
        if (_indexActif >= 0)
        {
            var p = _points[_indexActif];
            var ligne1 = p.Jour.ToString("dddd d MMMM", Format.Fr);
            var ligne2 = $"{Format.Montant(p.Total)} · {p.Nombre} vente(s)";
            const float l = 190, h = 46;
            var cx = MargeGauche + _indexActif * creneau + creneau / 2;
            var bx = Math.Clamp(cx - l / 2, 0, zone.Width - l);
            var by = MargeHaut;
            canvas.FillColor = Color.FromArgb("#0F172A");
            canvas.FillRoundedRectangle(bx, by, l, h, 6);
            canvas.FontColor = Colors.White;
            canvas.FontSize = 12;
            canvas.DrawString(ligne1, bx + 10, by + 5, l - 20, 18, HorizontalAlignment.Left, VerticalAlignment.Center);
            canvas.DrawString(ligne2, bx + 10, by + 23, l - 20, 18, HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }
}

/// <summary>Barres horizontales fines (10 px) : nom et détail au-dessus, montant en bout de barre.</summary>
public class BarresHorizontales : VerticalStackLayout
{
    private const double ReserveEtiquette = 96;
    private readonly List<(BoxView barre, double fraction)> _barres = new();

    public BarresHorizontales()
    {
        SizeChanged += (_, _) => Ajuster();
    }

    public void Afficher(IReadOnlyList<ValeurNommee> valeurs, string messageVide)
    {
        Children.Clear();
        _barres.Clear();
        if (valeurs.Count == 0 || valeurs.All(v => v.Valeur <= 0))
        {
            var vide = U.Texte(messageVide, 13, Charte.EncreSecondaire);
            vide.HorizontalOptions = LayoutOptions.Center;
            vide.Margin = new Thickness(0, 24);
            Children.Add(vide);
            return;
        }

        var max = valeurs.Max(v => v.Valeur);
        foreach (var v in valeurs)
        {
            var entete = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            var nom = U.Texte(v.Nom, 13, Charte.Encre, true);
            nom.LineBreakMode = LineBreakMode.TailTruncation;
            entete.Add(nom, 0);
            entete.Add(U.Texte(v.Detail, 12, Charte.EncreSecondaire), 1);

            var barre = new BoxView
            {
                Color = Charte.Serie, HeightRequest = 10, CornerRadius = new CornerRadius(0, 4, 0, 4),
                VerticalOptions = LayoutOptions.Center
            };
            var montant = U.Texte(Format.Montant(v.Valeur), 12, Charte.Encre, true);
            montant.Margin = new Thickness(8, 0, 0, 0);
            montant.VerticalOptions = LayoutOptions.Center;
            var ligneBarre = new HorizontalStackLayout { Margin = new Thickness(0, 6, 0, 0), Children = { barre, montant } };

            Children.Add(new VerticalStackLayout { Margin = new Thickness(0, 0, 0, 14), Children = { entete, ligneBarre } });
            _barres.Add((barre, max > 0 ? v.Valeur / max : 0));
        }
        Ajuster();
    }

    private void Ajuster()
    {
        if (Width <= 0) return;
        var utile = Math.Max(20, Width - ReserveEtiquette);
        foreach (var (barre, fraction) in _barres)
            barre.WidthRequest = Math.Max(fraction * utile, fraction > 0 ? 3 : 0);
    }
}

/// <summary>Jauges de stock : remplissage = stock / (2 × seuil), état en couleur + icône + libellé.</summary>
public class JaugesStock : VerticalStackLayout
{
    public void Afficher(IReadOnlyList<Produit> produits)
    {
        Children.Clear();
        if (produits.Count == 0)
        {
            var vide = U.Texte("Aucun produit enregistré", 13, Charte.EncreSecondaire);
            vide.HorizontalOptions = LayoutOptions.Center;
            vide.Margin = new Thickness(0, 24);
            Children.Add(vide);
            return;
        }

        foreach (var p in produits)
        {
            var (couleur, icone, libelle) = Etat(p);

            var etat = new HorizontalStackLayout { Spacing = 5 };
            etat.Children.Add(new Microsoft.Maui.Controls.Shapes.Path
            {
                Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(icone)!,
                Fill = couleur, WidthRequest = 12, HeightRequest = 12, Aspect = Stretch.Uniform,
                VerticalOptions = LayoutOptions.Center
            });
            etat.Children.Add(U.Texte(libelle, 12, Charte.EncreSecondaire));

            var entete = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            var nom = U.Texte(p.Nom, 13, Charte.Encre, true);
            nom.LineBreakMode = LineBreakMode.TailTruncation;
            entete.Add(nom, 0);
            entete.Add(etat, 1);

            var fraction = p.SeuilAlerte > 0 ? p.QuantiteStock / (2 * p.SeuilAlerte) : (p.QuantiteStock > 0 ? 1 : 0);
            fraction = Math.Clamp(fraction, 0, 1);
            var piste = new Grid
            {
                HeightRequest = 8, Margin = new Thickness(0, 6, 0, 4),
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(Math.Max(fraction, 0.0001), GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(Math.Max(1 - fraction, 0.0001), GridUnitType.Star))
                }
            };
            var fond = new BoxView { Color = Charte.Piste, CornerRadius = 4 };
            piste.Add(fond, 0);
            Grid.SetColumnSpan(fond, 2);
            if (fraction > 0) piste.Add(new BoxView { Color = couleur, CornerRadius = 4 }, 0);

            Children.Add(new VerticalStackLayout
            {
                Margin = new Thickness(0, 0, 0, 14),
                Children =
                {
                    entete, piste,
                    U.Texte($"{Format.Nombre(p.QuantiteStock)} {p.Unite} en stock · seuil {Format.Nombre(p.SeuilAlerte)}", 11, Charte.EncreSecondaire)
                }
            });
        }
    }

    private static (Color couleur, string icone, string libelle) Etat(Produit p)
    {
        const string croix = "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M8,7 L12,11 L16,7 L17,8 L13,12 L17,16 L16,17 L12,13 L8,17 L7,16 L11,12 L7,8 Z";
        const string alerte = "M12,2 L23,21 H1 Z M11,9 V15 H13 V9 Z M11,17 V19 H13 V17 Z";
        const string valide = "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M10.5,16 L6,11.5 L7.4,10.1 L10.5,13.2 L16.6,7.1 L18,8.5 Z";

        if (p.QuantiteStock <= 0) return (Charte.Critique, croix, "Rupture");
        if (p.QuantiteStock <= p.SeuilAlerte) return (Charte.Critique, alerte, "Sous le seuil");
        if (p.QuantiteStock <= 2 * p.SeuilAlerte) return (Charte.Attention, alerte, "À surveiller");
        return (Charte.Bon, valide, "Suffisant");
    }
}

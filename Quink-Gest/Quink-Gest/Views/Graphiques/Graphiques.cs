using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Views.Graphiques
{
    /// <summary>Couleurs et formats communs aux graphiques (marques fines, encres de texte, grille discrète).</summary>
    internal static class Charte
    {
        public static readonly Brush Serie = Pinceau("#2563EB");
        public static readonly Brush SerieSurvol = Pinceau("#1D4ED8");
        public static readonly Brush Piste = Pinceau("#EEF2F7");
        public static readonly Brush Grille = Pinceau("#EEF2F6");
        public static readonly Brush LigneBase = Pinceau("#CBD5E1");
        public static readonly Brush Encre = Pinceau("#0F172A");
        public static readonly Brush EncreSecondaire = Pinceau("#64748B");

        // Palette d'états (toujours accompagnée d'une icône et d'un libellé)
        public static readonly Brush Bon = Pinceau("#0AAC23");
        public static readonly Brush Attention = Pinceau("#FBB315");
        public static readonly Brush Critique = Pinceau("#DC3C3D");

        public static readonly CultureInfo Fr = new("fr-FR");

        public static Brush Pinceau(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        /// <summary>Montant complet : « 125 000 F ».</summary>
        public static string Montant(double v) => v.ToString("#,0", Fr) + " F";

        /// <summary>Graduation compacte au-delà de 10 000 : « 25 k », « 1,2 M ».</summary>
        public static string Compact(double v)
        {
            if (Math.Abs(v) >= 1_000_000) return (v / 1_000_000).ToString("0.#", Fr) + " M";
            if (Math.Abs(v) >= 10_000) return (v / 1_000).ToString("0.#", Fr) + " k";
            return v.ToString("#,0", Fr);
        }

        /// <summary>Maximum « rond » de l'axe et pas de graduation (4 intervalles).</summary>
        public static (double max, double pas) EchelleRonde(double valeurMax, int intervalles = 4)
        {
            if (valeurMax <= 0) return (intervalles, 1);
            var brut = valeurMax / intervalles;
            var puissance = Math.Pow(10, Math.Floor(Math.Log10(brut)));
            var pas = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * puissance).First(p => p >= brut);
            return (pas * intervalles, pas);
        }

        /// <summary>Barre arrondie de 4 px côté valeur, carrée côté ligne de base.</summary>
        public static Geometry ColonneArrondie(double x, double y, double largeur, double hauteur)
        {
            var r = Math.Min(4, Math.Min(largeur / 2, hauteur));
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(x, y + hauteur), true, true);
                c.LineTo(new Point(x, y + r), true, false);
                c.ArcTo(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
                c.LineTo(new Point(x + largeur - r, y), true, false);
                c.ArcTo(new Point(x + largeur, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
                c.LineTo(new Point(x + largeur, y + hauteur), true, false);
            }
            g.Freeze();
            return g;
        }

        public static TextBlock Texte(string texte, double taille, Brush encre, FontWeight? graisse = null) => new()
        {
            Text = texte,
            FontSize = taille,
            Foreground = encre,
            FontWeight = graisse ?? FontWeights.Normal
        };
    }

    /// <summary>
    /// Histogramme vertical d'une série (chiffre d'affaires par jour). Colonnes ≤ 24 px,
    /// grille horizontale discrète, valeur affichée sur le jour courant et le maximum,
    /// infobulle sur chaque jour (zone de survol plus large que la colonne).
    /// </summary>
    public class GraphiqueColonnes : Canvas
    {
        private IReadOnlyList<PointJour> _points = Array.Empty<PointJour>();

        public GraphiqueColonnes()
        {
            ClipToBounds = true;
            SizeChanged += (_, _) => Dessiner();
        }

        public void Afficher(IReadOnlyList<PointJour> points)
        {
            _points = points;
            Dessiner();
        }

        private void Dessiner()
        {
            Children.Clear();
            if (_points.Count == 0 || ActualWidth < 50 || ActualHeight < 50) return;

            const double margeGauche = 52, margeBas = 26, margeHaut = 24, margeDroite = 4;
            var largeurZone = ActualWidth - margeGauche - margeDroite;
            var hauteurZone = ActualHeight - margeBas - margeHaut;
            var (max, pas) = Charte.EchelleRonde(_points.Max(p => p.Total));

            // Grille et graduations
            for (var v = 0.0; v <= max + pas / 2; v += pas)
            {
                var y = margeHaut + hauteurZone - v / max * hauteurZone;
                Children.Add(new Line
                {
                    X1 = margeGauche, X2 = margeGauche + largeurZone, Y1 = Math.Round(y) + 0.5, Y2 = Math.Round(y) + 0.5,
                    Stroke = v == 0 ? Charte.LigneBase : Charte.Grille, StrokeThickness = 1
                });
                var graduation = Charte.Texte(Charte.Compact(v), 11, Charte.EncreSecondaire);
                graduation.Width = margeGauche - 10;
                graduation.TextAlignment = TextAlignment.Right;
                SetLeft(graduation, 0);
                SetTop(graduation, y - 8);
                Children.Add(graduation);
            }

            var creneau = largeurZone / _points.Count;
            var largeurColonne = Math.Min(24, creneau * 0.6);
            var indexMax = _points.Select((p, i) => (p, i)).OrderByDescending(t => t.p.Total).First().i;

            for (var i = 0; i < _points.Count; i++)
            {
                var p = _points[i];
                var x = margeGauche + i * creneau + (creneau - largeurColonne) / 2;
                var hauteur = max > 0 ? p.Total / max * hauteurZone : 0;
                var yHaut = margeHaut + hauteurZone - hauteur;

                Path? colonne = null;
                if (hauteur > 0.5)
                {
                    colonne = new Path { Data = Charte.ColonneArrondie(x, yHaut, largeurColonne, hauteur), Fill = Charte.Serie };
                    Children.Add(colonne);
                }

                // Libellé de l'axe des X : un jour sur deux si l'espace manque, toujours le dernier
                var estAujourdhui = i == _points.Count - 1;
                if (creneau >= 40 || i % 2 == (_points.Count - 1) % 2)
                {
                    var etiquette = Charte.Texte(estAujourdhui ? "Auj." : p.Jour.ToString("dd/MM", Charte.Fr), 11,
                        estAujourdhui ? Charte.Encre : Charte.EncreSecondaire,
                        estAujourdhui ? FontWeights.SemiBold : FontWeights.Normal);
                    etiquette.Width = creneau;
                    etiquette.TextAlignment = TextAlignment.Center;
                    SetLeft(etiquette, margeGauche + i * creneau);
                    SetTop(etiquette, margeHaut + hauteurZone + 6);
                    Children.Add(etiquette);
                }

                // Valeur sur la colonne : seulement aujourd'hui et le meilleur jour
                if ((estAujourdhui || i == indexMax) && p.Total > 0)
                {
                    var valeur = Charte.Texte(Charte.Compact(p.Total), 11, Charte.Encre, FontWeights.SemiBold);
                    valeur.Width = Math.Max(creneau, 60);
                    valeur.TextAlignment = TextAlignment.Center;
                    SetLeft(valeur, margeGauche + i * creneau + creneau / 2 - valeur.Width / 2);
                    SetTop(valeur, yHaut - 18);
                    Children.Add(valeur);
                }

                // Zone de survol sur toute la hauteur du créneau
                var zone = new Rectangle { Width = creneau, Height = hauteurZone + margeHaut, Fill = Brushes.Transparent };
                SetLeft(zone, margeGauche + i * creneau);
                SetTop(zone, 0);
                zone.ToolTip = $"{p.Jour.ToString("dddd d MMMM", Charte.Fr)}\n{Charte.Montant(p.Total)} · {p.Nombre} vente(s)";
                ToolTipService.SetInitialShowDelay(zone, 100);
                if (colonne != null)
                {
                    var c = colonne;
                    zone.MouseEnter += (_, _) => c.Fill = Charte.SerieSurvol;
                    zone.MouseLeave += (_, _) => c.Fill = Charte.Serie;
                }
                Children.Add(zone);
            }
        }
    }

    /// <summary>
    /// Barres horizontales d'une seule mesure par catégorie : nom et détail au-dessus,
    /// barre fine (10 px) arrondie côté valeur, montant en bout de barre.
    /// </summary>
    public class BarresHorizontales : StackPanel
    {
        private IReadOnlyList<ValeurNommee> _valeurs = Array.Empty<ValeurNommee>();
        private string _messageVide = "Aucune donnée";
        private const double ReserveEtiquette = 96;

        public BarresHorizontales()
        {
            SizeChanged += (_, e) => { if (e.WidthChanged) Dessiner(); };
        }

        public void Afficher(IReadOnlyList<ValeurNommee> valeurs, string messageVide)
        {
            _valeurs = valeurs;
            _messageVide = messageVide;
            Dessiner();
        }

        private void Dessiner()
        {
            Children.Clear();
            if (_valeurs.Count == 0 || _valeurs.All(v => v.Valeur <= 0))
            {
                Children.Add(new TextBlock
                {
                    Text = _messageVide, Foreground = Charte.EncreSecondaire, FontSize = 13,
                    Margin = new Thickness(0, 24, 0, 24), HorizontalAlignment = HorizontalAlignment.Center
                });
                return;
            }

            var max = _valeurs.Max(v => v.Valeur);
            var largeurUtile = Math.Max(20, ActualWidth - ReserveEtiquette);

            foreach (var v in _valeurs)
            {
                var ligne = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };

                var entete = new DockPanel();
                var detail = Charte.Texte(v.Detail, 12, Charte.EncreSecondaire);
                DockPanel.SetDock(detail, Dock.Right);
                entete.Children.Add(detail);
                var nom = Charte.Texte(v.Nom, 13, Charte.Encre, FontWeights.SemiBold);
                nom.TextTrimming = TextTrimming.CharacterEllipsis;
                entete.Children.Add(nom);
                ligne.Children.Add(entete);

                var barre = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
                var largeur = max > 0 ? v.Valeur / max * largeurUtile : 0;
                barre.Children.Add(new Border
                {
                    Width = Math.Max(largeur, v.Valeur > 0 ? 3 : 0), Height = 10,
                    CornerRadius = new CornerRadius(0, 4, 4, 0), Background = Charte.Serie,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var montant = Charte.Texte(Charte.Montant(v.Valeur), 12, Charte.Encre, FontWeights.SemiBold);
                montant.Margin = new Thickness(8, 0, 0, 0);
                montant.VerticalAlignment = VerticalAlignment.Center;
                barre.Children.Add(montant);
                ligne.Children.Add(barre);

                ligne.ToolTip = $"{v.Nom}\n{Charte.Montant(v.Valeur)}{(string.IsNullOrEmpty(v.Detail) ? "" : " · " + v.Detail)}";
                ligne.Background = Brushes.Transparent;
                Children.Add(ligne);
            }
        }
    }

    /// <summary>
    /// Jauges de stock : remplissage = stock rapporté à deux fois le seuil d'alerte,
    /// couleur d'état toujours doublée d'une icône et d'un libellé.
    /// </summary>
    public class JaugesStock : StackPanel
    {
        public void Afficher(IReadOnlyList<Produit> produits)
        {
            Children.Clear();
            if (produits.Count == 0)
            {
                Children.Add(new TextBlock
                {
                    Text = "Aucun produit enregistré", Foreground = Charte.EncreSecondaire, FontSize = 13,
                    Margin = new Thickness(0, 24, 0, 24), HorizontalAlignment = HorizontalAlignment.Center
                });
                return;
            }

            foreach (var p in produits)
            {
                var (couleur, icone, libelle) = Etat(p);

                var ligne = new StackPanel { Margin = new Thickness(0, 0, 0, 14), Background = Brushes.Transparent };

                var entete = new DockPanel();
                var etat = new StackPanel { Orientation = Orientation.Horizontal };
                etat.Children.Add(new Path
                {
                    Data = Geometry.Parse(icone), Fill = couleur, Width = 12, Height = 12,
                    Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0)
                });
                etat.Children.Add(Charte.Texte(libelle, 12, Charte.EncreSecondaire));
                DockPanel.SetDock(etat, Dock.Right);
                entete.Children.Add(etat);
                var nom = Charte.Texte(p.Nom, 13, Charte.Encre, FontWeights.SemiBold);
                nom.TextTrimming = TextTrimming.CharacterEllipsis;
                entete.Children.Add(nom);
                ligne.Children.Add(entete);

                var fraction = p.SeuilAlerte > 0 ? p.QuantiteStock / (2 * p.SeuilAlerte) : (p.QuantiteStock > 0 ? 1 : 0);
                fraction = Math.Clamp(fraction, 0, 1);
                var piste = new Grid { Height = 8, Margin = new Thickness(0, 6, 0, 4) };
                piste.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(fraction, GridUnitType.Star) });
                piste.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - fraction, GridUnitType.Star) });
                var fond = new Border { Background = Charte.Piste, CornerRadius = new CornerRadius(4) };
                Grid.SetColumnSpan(fond, 2);
                piste.Children.Add(fond);
                if (fraction > 0)
                    piste.Children.Add(new Border { Background = couleur, CornerRadius = new CornerRadius(4) });
                ligne.Children.Add(piste);

                ligne.Children.Add(Charte.Texte(
                    $"{p.QuantiteStock:#,0.##} {p.Unite} en stock · seuil {p.SeuilAlerte:#,0.##}", 11, Charte.EncreSecondaire));
                ligne.ToolTip = $"{p.Nom} — {libelle}\nStock : {p.QuantiteStock:#,0.##} {p.Unite}\nSeuil d'alerte : {p.SeuilAlerte:#,0.##}";
                Children.Add(ligne);
            }
        }

        private static (Brush couleur, string icone, string libelle) Etat(Produit p)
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
}

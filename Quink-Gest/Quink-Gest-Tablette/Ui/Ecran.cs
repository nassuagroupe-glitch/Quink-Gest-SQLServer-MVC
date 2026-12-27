namespace QuinkGest.Tablette.Ui;

/// <summary>
/// Format de l'appareil. Sur téléphone (moins de 600 dp de large) l'application s'affiche en portrait,
/// avec des dimensions réduites et des panneaux empilés ; sur tablette elle garde la disposition du PC.
/// </summary>
public static class Ecran
{
    public static readonly bool Telephone =
        Android.App.Application.Context.Resources?.Configuration?.SmallestScreenWidthDp is > 0 and < 600;

    /// <summary>Choisit la dimension selon l'appareil.</summary>
    public static T Selon<T>(T tablette, T telephone) => Telephone ? telephone : tablette;

    /// <summary>Taille de police : textes courants légèrement réduits, grands titres nettement réduits.</summary>
    public static double Police(double taille) =>
        !Telephone ? taille : taille <= 14 ? Math.Max(10, taille - 1) : Math.Max(13, taille * 0.78);

    /// <summary>Téléphone : icônes de la barre d'état claires sur fond sombre, ou l'inverse.</summary>
    public static void BarreEtat(bool fondSombre)
    {
        if (!Telephone || Platform.CurrentActivity?.Window is not { } fenetre) return;
        var controle = AndroidX.Core.View.WindowCompat.GetInsetsController(fenetre, fenetre.DecorView);
        if (controle == null) return;
        controle.AppearanceLightStatusBars = !fondSombre;
        controle.AppearanceLightNavigationBars = !fondSombre;
    }
}

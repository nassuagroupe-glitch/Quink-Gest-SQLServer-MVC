using System.Globalization;

namespace QuinkGest.Licences;

public enum Formule : byte { UnAn = 1, TroisAns = 2, AVie = 3 }

/// <summary>Tarifs par magasin.</summary>
public static class Tarifs
{
    public static readonly Formule[] Toutes = { Formule.UnAn, Formule.TroisAns, Formule.AVie };

    public static int Prix(Formule f) => f switch { Formule.UnAn => 25_000, Formule.TroisAns => 50_000, _ => 100_000 };

    public static string Libelle(Formule f) => f switch { Formule.UnAn => "1 an", Formule.TroisAns => "3 ans", _ => "À vie" };

    public static string PrixAffiche(Formule f) => Montant(Prix(f));

    public static string Montant(int prix) =>
        prix.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '\u00A0') + "\u00A0F\u00A0CFA";

    /// <summary>Dernier jour couvert par une période commençant le jour <paramref name="debut"/> ; null pour une licence à vie.</summary>
    public static DateOnly? DernierJour(Formule f, DateOnly debut)
    {
        if (f == Formule.AVie) return null;
        var annees = f == Formule.UnAn ? 1 : 3;
        // Les deux calculs ne diffèrent qu'autour du 29 février : le plus favorable au client est retenu.
        var a = debut.AddYears(annees).AddDays(-1);
        var b = debut.AddDays(-1).AddYears(annees);
        return a > b ? a : b;
    }
}

/// <summary>Coordonnées du vendeur affichées dans l'application.</summary>
public static class Vendeur
{
    public const string Contact = "Nassua Group : +225 01 01 10 37 01 (appel ou WhatsApp)";
    public const string WhatsApp = "2250101103701";
}

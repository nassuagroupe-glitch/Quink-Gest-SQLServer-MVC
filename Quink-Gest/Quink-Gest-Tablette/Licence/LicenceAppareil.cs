using QuinkGest.Licences;
using QuinkGest.Models.Database;
using QuinkGest.Models.Repository;

namespace QuinkGest.Tablette.Licence;

/// <summary>Licence de cet appareil, préparée au lancement de l'application.</summary>
public static class LicenceAppareil
{
    private static GestionLicence? _gestion;

    public static GestionLicence Gestion => _gestion ?? throw new InvalidOperationException("Licence non initialisée.");
    public static EtatLicence Etat => Gestion.Etat();

    /// <summary>Nom imposé par la licence dans la base locale ; null pendant l'essai ou sur la base du PC.</summary>
    public static string? NomImpose => DatabaseHelper.EstLocale ? Etat.Magasin : null;

    public static void Demarrer()
    {
        if (_gestion != null) return;
        var identifiant = Android.Provider.Settings.Secure.GetString(
            Android.App.Application.Context.ContentResolver, Android.Provider.Settings.Secure.AndroidId);
        _gestion = new GestionLicence(new StockLicence(Path.Combine(FileSystem.AppDataDirectory, "licence.db")),
            identifiant, TimeProvider.System, ClePublique.Spki);
        VerrouLicence.EcriturePermise = () => Etat.PermetEcriture;
    }
}

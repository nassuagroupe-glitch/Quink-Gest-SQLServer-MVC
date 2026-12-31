using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace QuinkGest.Generateur;

/// <summary>
/// Paire de clés du vendeur, créée une seule fois. Sans la clé privée, plus aucun code ne peut être émis :
/// une clé disparue n'est donc jamais remplacée en silence s'il existe déjà un historique.
/// </summary>
public sealed class CoffreCles
{
    private sealed record Fichier(string Algorithme, string ClePrivee, string ClePublique, DateTime CreeeLe);

    public const string NomFichier = "cle-privee.json";
    public static string DossierParDefaut =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Générateur de licences QuinkGest");

    private readonly byte[] _pkcs8;
    public string Dossier { get; }
    public string ClePublique { get; }

    private CoffreCles(string dossier, byte[] pkcs8, string clePublique) => (Dossier, _pkcs8, ClePublique) = (dossier, pkcs8, clePublique);

    public static CoffreCles OuvrirOuCreer(string dossier)
    {
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, NomFichier);
        if (!File.Exists(chemin))
        {
            if (File.Exists(Path.Combine(dossier, Historique.NomFichier)))
                throw new InvalidDataException($"La clé privée est introuvable. Remettez votre sauvegarde de « {NomFichier} » dans :\n{dossier}");
            using var cle = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var nouveau = new Fichier("ECDSA-P256", Convert.ToBase64String(cle.ExportPkcs8PrivateKey()),
                Convert.ToBase64String(cle.ExportSubjectPublicKeyInfo()), DateTime.Now);
            using var flux = new FileStream(chemin, FileMode.CreateNew);
            JsonSerializer.Serialize(flux, nouveau, new JsonSerializerOptions { WriteIndented = true });
        }
        var f = JsonSerializer.Deserialize<Fichier>(File.ReadAllText(chemin)) ?? throw new InvalidDataException("Fichier de clé illisible.");
        return new(dossier, Convert.FromBase64String(f.ClePrivee), f.ClePublique);
    }

    public ECDsa ClePrivee()
    {
        var cle = ECDsa.Create();
        cle.ImportPkcs8PrivateKey(_pkcs8, out _);
        return cle;
    }

    /// <summary>Copie la clé et l'historique dans un nouveau sous-dossier daté ; renvoie son chemin.</summary>
    public string Sauvegarder(string destination)
    {
        var cible = Path.Combine(destination, $"Sauvegarde licences QuinkGest {DateTime.Now:yyyy-MM-dd HH-mm-ss}");
        Directory.CreateDirectory(cible);
        foreach (var nom in new[] { NomFichier, Historique.NomFichier })
            if (File.Exists(Path.Combine(Dossier, nom))) File.Copy(Path.Combine(Dossier, nom), Path.Combine(cible, nom));
        return cible;
    }
}

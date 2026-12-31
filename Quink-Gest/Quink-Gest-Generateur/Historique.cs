using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using QuinkGest.Licences;

namespace QuinkGest.Generateur;

/// <summary>Une licence émise (ligne de l'historique).</summary>
public sealed record Vente(DateTime Date, string Magasin, string Numero, Formule Formule, int Prix, DateOnly? Fin, string Id, string Code)
{
    public string DateTexte => Date.ToString("dd/MM/yyyy HH:mm");
    public string FormuleTexte => Tarifs.Libelle(Formule);
    public string PrixTexte => Tarifs.Montant(Prix);
    public string FinTexte => Fin is { } f ? EtatLicence.Texte(f) : "À vie";
}

public sealed class Historique
{
    public const string NomFichier = "historique.json";
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string _chemin;
    private readonly List<Vente> _ventes;

    public Historique(string dossier)
    {
        _chemin = Path.Combine(dossier, NomFichier);
        _ventes = File.Exists(_chemin) ? JsonSerializer.Deserialize<List<Vente>>(File.ReadAllText(_chemin), Options) ?? new() : new();
    }

    public IEnumerable<Vente> Recentes => _ventes.AsEnumerable().Reverse();

    public Vente? DerniereDe(string numero) => _ventes.LastOrDefault(v => v.Numero == numero);

    public void Ajouter(Vente vente)
    {
        // Écriture dans un fichier provisoire : une coupure de courant n'abîme pas l'historique existant.
        File.WriteAllText(_chemin + ".tmp", JsonSerializer.Serialize(_ventes.Append(vente), Options));
        File.Move(_chemin + ".tmp", _chemin, overwrite: true);
        _ventes.Add(vente);
    }
}

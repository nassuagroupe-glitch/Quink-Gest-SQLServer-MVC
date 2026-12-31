using QuinkGest.Licences;

namespace QuinkGest.Generateur;

/// <summary>Émet les codes signés et les inscrit dans l'historique.</summary>
public sealed class Emetteur(CoffreCles coffre, Historique historique, TimeProvider horloge)
{
    private DateOnly Aujourdhui => DateOnly.FromDateTime(horloge.GetLocalNow().DateTime);

    /// <summary>Aujourd'hui, ou le lendemain de la période en cours : aucun jour d'essai ou payé n'est perdu.</summary>
    public DateOnly DebutPropose(string? numero, DateOnly? finEnCours)
    {
        var n = NumeroMagasin.Normaliser(numero);
        var fin = new[] { finEnCours, n is null ? null : historique.DerniereDe(n)?.Fin }.Max();
        return fin >= Aujourdhui ? fin.Value.AddDays(1) : Aujourdhui;
    }

    public Vente Emettre(string numero, string magasin, Formule formule, DateOnly debut) =>
        Enregistrer(CodeLicence.Nouveau(numero, magasin, formule, Aujourdhui, Tarifs.DernierJour(formule, debut)), Tarifs.Prix(formule));

    /// <summary>Nouveau code gratuit, avec la même fin (code perdu, date du téléphone déréglée…).</summary>
    public Vente Reemettre(Vente v) => Enregistrer(CodeLicence.Nouveau(v.Numero, v.Magasin, v.Formule, Aujourdhui, v.Fin), 0);

    private Vente Enregistrer(CodeLicence code, int prix)
    {
        using var cle = coffre.ClePrivee();
        var vente = new Vente(horloge.GetLocalNow().DateTime, code.Magasin, code.Numero, code.Formule, prix, code.Fin, code.Id, code.Signer(cle));
        historique.Ajouter(vente);
        return vente;
    }

    public static string Reponse(Vente v) =>
        $"Bonjour, voici la licence QuinkGest de « {v.Magasin} » ({v.FormuleTexte}, " +
        $"{(v.Fin is null ? "sans date de fin" : "valable jusqu'au " + v.FinTexte)}).\n" +
        "Dans QuinkGest, ouvrez Menu > Licence, collez tout ce message et touchez Activer. " +
        "Faites de même sur les autres appareils du magasin.\n\n" +
        $"Code : {v.Code}";
}

using System.Globalization;

namespace QuinkGest.Licences;

public enum StatutLicence { Essai, Activee, AVie, Expiree }

/// <summary>État de la licence ; <see cref="Fin"/> est le dernier jour couvert (null : à vie), <see cref="Magasin"/> null pendant l'essai.</summary>
public sealed record EtatLicence(string Numero, string? Magasin, StatutLicence Statut, DateOnly? Fin, int JoursRestants)
{
    public const int DureeEssaiJours = 35;
    public const int SeuilAlerteJours = 7;
    public const string MessageExpiree =
        "Licence expirée : activez QuinkGest pour enregistrer (Nassua Group, +225 01 01 10 37 01).";

    public bool PermetEcriture => Statut != StatutLicence.Expiree;
    public bool FinProche => Statut is StatutLicence.Essai or StatutLicence.Activee && JoursRestants <= SeuilAlerteJours;

    private string Jours => JoursRestants == 1 ? "dernier jour" : $"{JoursRestants} jours restants";

    public string Resume => Statut switch
    {
        StatutLicence.Essai => $"Version d'essai : {Jours}",
        StatutLicence.Activee => $"Licence active jusqu'au {Texte(Fin!.Value)}" + (FinProche ? $" : {Jours}" : ""),
        StatutLicence.AVie => "Licence à vie",
        _ => $"{(Magasin is null ? "Essai terminé" : "Licence expirée")} depuis le {Texte(Fin!.Value.AddDays(1))} : consultation seule"
    };

    public static string Texte(DateOnly d) => d.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);

    public static EtatLicence Calculer(string numero, DateOnly debutEssai, CodeLicence? code, DateOnly aujourdhui)
    {
        if (code is { Fin: null }) return new(numero, code.Magasin, StatutLicence.AVie, null, 0);
        var fin = code?.Fin ?? debutEssai.AddDays(DureeEssaiJours - 1);
        var restants = fin.DayNumber - aujourdhui.DayNumber + 1;
        return restants <= 0
            ? new(numero, code?.Magasin, StatutLicence.Expiree, fin, 0)
            : new(numero, code?.Magasin, code is null ? StatutLicence.Essai : StatutLicence.Activee, fin, restants);
    }
}

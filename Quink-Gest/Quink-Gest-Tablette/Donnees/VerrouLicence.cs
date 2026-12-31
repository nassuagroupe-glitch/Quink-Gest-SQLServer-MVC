using QuinkGest.Licences;

namespace QuinkGest.Models.Repository;

/// <summary>Lecture seule quand la licence est expirée : contrôlée à chaque commande SQL (voir SqlCommand).</summary>
public static class VerrouLicence
{
    private static readonly AsyncLocal<bool> Leve = new();

    /// <summary>Renseigné au démarrage de l'application.</summary>
    public static Func<bool> EcriturePermise { get; set; } = () => true;

    public static void Verifier(string sql)
    {
        if (sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) || Leve.Value || EcriturePermise()) return;
        throw new InvalidOperationException(EtatLicence.MessageExpiree);
    }

    /// <summary>Création du premier compte : toujours permise, sinon l'écran d'activation serait inaccessible.</summary>
    public static T SansVerrou<T>(Func<T> action)
    {
        Leve.Value = true;
        try { return action(); }
        finally { Leve.Value = false; }
    }
}

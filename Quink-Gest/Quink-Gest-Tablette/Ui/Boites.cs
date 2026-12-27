using QuinkGest.Models.Database;

namespace QuinkGest.Tablette.Ui;

/// <summary>Messages (MessageBox du PC) et exécution des accès base hors du fil d'interface.</summary>
public static class Boites
{
    private static Page? PageActive => Application.Current?.Windows.FirstOrDefault()?.Page;

    public static Task Message(string titre, string message) =>
        PageActive?.DisplayAlertAsync(titre, message, "OK") ?? Task.CompletedTask;

    /// <summary>Affiche le résultat d'une action d'un contrôleur (« Succès » ou « Erreur »).</summary>
    public static Task Resultat(bool succes, string message) => Message(succes ? "Succès" : "Erreur", message);

    public static async Task<bool> Confirmer(string message) =>
        PageActive != null && await PageActive.DisplayAlertAsync("Confirmation", message, "Oui", "Non");

    /// <summary>
    /// Exécute un accès à la base (réseau Wi-Fi) en arrière-plan pour ne pas figer l'écran.
    /// En cas d'échec (PC éteint, Wi-Fi coupé…), affiche un message et renvoie la valeur par défaut.
    /// </summary>
    public static async Task<T?> Base<T>(Func<T> acces)
    {
        try
        {
            return await Task.Run(acces);
        }
        catch (Exception ex)
        {
            await ServeurInjoignable(ex);
            return default;
        }
    }

    /// <summary>Exécute une action d'un contrôleur, affiche son message et renvoie true si elle a réussi.</summary>
    public static async Task<bool> Action(Func<(bool succes, string message)> action)
    {
        try
        {
            var (succes, message) = await Task.Run(action);
            await Resultat(succes, message);
            return succes;
        }
        catch (Exception ex)
        {
            await ServeurInjoignable(ex);
            return false;
        }
    }

    private static Task ServeurInjoignable(Exception ex) => DatabaseHelper.EstLocale
        ? Message("Erreur", $"Accès aux données impossible.\n\nDétail : {ex.GetBaseException().Message}")
        : Message("Serveur injoignable",
            "Impossible de joindre la base de données du PC. Vérifiez que le PC est allumé et que cet appareil " +
            $"est connecté au même réseau Wi-Fi.\n\nDétail : {ex.GetBaseException().Message}");
}

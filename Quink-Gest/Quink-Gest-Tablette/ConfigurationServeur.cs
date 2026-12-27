using QuinkGest.Models.Database;

namespace QuinkGest.Tablette;

/// <summary>
/// Adresse du PC et compte SQL utilisés pour joindre la base partagée.
/// Le mot de passe est conservé dans le stockage sécurisé Android (chiffré).
/// </summary>
public static class ConfigurationServeur
{
    private const string CleMotDePasse = "serveur_mot_de_passe";

    public static string Adresse
    {
        get => Preferences.Get("serveur_adresse", "");
        set => Preferences.Set("serveur_adresse", value.Trim());
    }

    public static string Port
    {
        get => Preferences.Get("serveur_port", "14330");
        set => Preferences.Set("serveur_port", value.Trim());
    }

    public static string Compte
    {
        get => Preferences.Get("serveur_compte", "quinkgest_tablette");
        set => Preferences.Set("serveur_compte", value.Trim());
    }

    public static string Description => string.IsNullOrEmpty(Port) ? Adresse : $"{Adresse}, port {Port}";

    public static Task<string?> MotDePasse() => SecureStorage.Default.GetAsync(CleMotDePasse);

    public static Task EnregistrerMotDePasse(string motDePasse) => SecureStorage.Default.SetAsync(CleMotDePasse, motDePasse);

    /// <summary>
    /// Au lancement : utilise le serveur du PC s'il est configuré, sinon la base locale de l'appareil.
    /// </summary>
    public static async Task Demarrer()
    {
        if (!await Appliquer())
            await Task.Run(() => DatabaseHelper.ConfigurerBaseLocale(Path.Combine(FileSystem.AppDataDirectory, "quinkgest.db")));
    }

    /// <summary>Configure DatabaseHelper avec les paramètres enregistrés ; false s'ils sont incomplets.</summary>
    public static async Task<bool> Appliquer()
    {
        var motDePasse = await MotDePasse();
        if (string.IsNullOrWhiteSpace(Adresse) || string.IsNullOrEmpty(motDePasse)) return false;
        Configurer(Adresse, Port, Compte, motDePasse);
        return true;
    }

    public static void Configurer(string adresse, string port, string compte, string motDePasse) =>
        DatabaseHelper.ConfigurerServeurSql(
            string.IsNullOrWhiteSpace(port) ? adresse.Trim() : $"{adresse.Trim()},{port.Trim()}", compte.Trim(), motDePasse);

    /// <summary>
    /// Recherche le PC sur le réseau Wi-Fi local (l'adresse attribuée par la box peut changer) :
    /// interroge le port SQL Server de toutes les adresses du sous-réseau /24 de la tablette.
    /// Renvoie l'adresse trouvée, ou null.
    /// </summary>
    public static async Task<string?> RechercherPc(string port)
    {
        if (!int.TryParse(port, out var numeroPort)) numeroPort = 14330;
        var locale = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                                 && !System.Net.IPAddress.IsLoopback(a)
                                 && a.GetAddressBytes() is [192, 168, _, _] or [10, _, _, _] or [172, >= 16 and <= 31, _, _]);
        if (locale == null) return null;

        var octets = locale.GetAddressBytes();
        using var annulation = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        var essais = Enumerable.Range(1, 254).Where(i => i != octets[3]).Select(async i =>
        {
            var adresse = $"{octets[0]}.{octets[1]}.{octets[2]}.{i}";
            try
            {
                using var client = new System.Net.Sockets.TcpClient();
                using var delai = CancellationTokenSource.CreateLinkedTokenSource(annulation.Token);
                delai.CancelAfter(TimeSpan.FromMilliseconds(1500));
                await client.ConnectAsync(adresse, numeroPort, delai.Token);
                return adresse;
            }
            catch
            {
                return null;
            }
        });
        var trouvees = await Task.WhenAll(essais);
        return trouvees.FirstOrDefault(a => a != null);
    }

    /// <summary>
    /// Si l'adresse enregistrée ne répond plus, recherche le PC sur le réseau et, s'il est trouvé
    /// avec les mêmes identifiants, enregistre sa nouvelle adresse. Renvoie true si la base est joignable.
    /// </summary>
    public static async Task<bool> RetrouverPc()
    {
        var motDePasse = await MotDePasse();
        if (string.IsNullOrEmpty(motDePasse)) return false;
        var adresse = await RechercherPc(Port);
        if (adresse == null || adresse == Adresse) return false;
        try
        {
            Configurer(adresse, Port, Compte, motDePasse);
            await Task.Run(Tester);
            Adresse = adresse;
            return true;
        }
        catch
        {
            Configurer(Adresse, Port, Compte, motDePasse);
            return false;
        }
    }

    /// <summary>Ouvre une connexion pour vérifier que le serveur répond (lève une exception sinon).</summary>
    public static void Tester()
    {
        using var connexion = DatabaseHelper.ObtenirConnexion();
        using var commande = connexion.CreateCommand();
        commande.CommandText = "SELECT COUNT(*) FROM Utilisateurs";
        commande.ExecuteScalar();
    }
}

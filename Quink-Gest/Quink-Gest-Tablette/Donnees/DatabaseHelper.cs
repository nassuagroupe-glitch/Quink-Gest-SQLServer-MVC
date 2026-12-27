using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using QuinkGest.Models.Repository;

namespace QuinkGest.Models.Database;

/// <summary>
/// Point d'accès à la base pour l'application Android (remplace celui du PC) :
/// base locale de l'appareil par défaut, ou SQL Server du PC si un serveur est configuré.
/// </summary>
public static class DatabaseHelper
{
    private static string _chaineServeur = "";
    private static string _chaineLocale = "";

    /// <summary>Vrai si les données sont enregistrées sur l'appareil, sans serveur.</summary>
    public static bool EstLocale => _chaineServeur.Length == 0;

    /// <summary>Utilise la base locale (fichier créé avec ses tables si absent).</summary>
    public static void ConfigurerBaseLocale(string fichier)
    {
        _chaineLocale = new SqliteConnectionStringBuilder { DataSource = fichier, ForeignKeys = true }.ConnectionString;
        _chaineServeur = "";
        using var connexion = new SqliteConnection(_chaineLocale);
        connexion.Open();
        using var commande = connexion.CreateCommand();
        commande.CommandText = Schema;
        commande.ExecuteNonQuery();
    }

    /// <summary>Connexion par compte SQL au serveur du PC (ex. « 192.168.1.10,14330 »).</summary>
    public static void ConfigurerServeurSql(string serveur, string utilisateur, string motDePasse) =>
        _chaineServeur = new SqlConnectionStringBuilder
        {
            DataSource = serveur,
            InitialCatalog = "QuinkGest",
            UserID = utilisateur,
            Password = motDePasse,
            Encrypt = SqlConnectionEncryptOption.Optional,
            TrustServerCertificate = true,
            ConnectTimeout = 10
        }.ConnectionString;

    public static ConnexionSql ObtenirConnexion()
    {
        System.Data.Common.DbConnection connexion =
            EstLocale ? new SqliteConnection(_chaineLocale) : new SqlConnection(_chaineServeur);
        connexion.Open();
        return new ConnexionSql(connexion);
    }

    // Mêmes tables et colonnes que la base SQL Server du PC.
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS Fournisseurs (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, Nom TEXT NOT NULL COLLATE NOCASE, Telephone TEXT, Adresse TEXT, Contact TEXT);
        CREATE TABLE IF NOT EXISTS Produits (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, Nom TEXT NOT NULL COLLATE NOCASE, Reference TEXT, Categorie TEXT,
            Unite TEXT DEFAULT 'piece', PrixAchat REAL DEFAULT 0, PrixVente REAL NOT NULL, QuantiteStock REAL DEFAULT 0,
            SeuilAlerte REAL DEFAULT 5, FournisseurId INTEGER NULL REFERENCES Fournisseurs(Id),
            DateCreation TEXT, DateModification TEXT);
        CREATE TABLE IF NOT EXISTS Clients (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, Nom TEXT NOT NULL COLLATE NOCASE, Telephone TEXT, Adresse TEXT, Email TEXT);
        CREATE TABLE IF NOT EXISTS Ventes (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, Numero TEXT UNIQUE, ClientNom TEXT, MontantTotal REAL DEFAULT 0,
            ModePaiement TEXT, VendeurNom TEXT, DateVente TEXT, MontantPaye REAL NOT NULL DEFAULT 0,
            DateDerniereRelance TEXT NULL, ClientId INTEGER NULL REFERENCES Clients(Id));
        CREATE TABLE IF NOT EXISTS LignesVente (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, VenteId INTEGER NOT NULL REFERENCES Ventes(Id),
            ProduitId INTEGER NOT NULL REFERENCES Produits(Id), NomProduit TEXT, Unite TEXT, Quantite REAL, PrixUnitaire REAL);
        CREATE TABLE IF NOT EXISTS MouvementsStock (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, ProduitId INTEGER NOT NULL REFERENCES Produits(Id), Type TEXT,
            Quantite REAL, Motif TEXT, FournisseurId INTEGER NULL, Date TEXT);
        CREATE TABLE IF NOT EXISTS Utilisateurs (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, NomUtilisateur TEXT UNIQUE NOT NULL COLLATE NOCASE,
            MotDePasseHash TEXT NOT NULL, NomComplet TEXT, Role TEXT DEFAULT 'vendeur');
        CREATE TABLE IF NOT EXISTS Depenses (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, Description TEXT NOT NULL, Montant REAL NOT NULL, Categorie TEXT, DateDepense TEXT);
        CREATE TABLE IF NOT EXISTS Parametres (
            Id INTEGER PRIMARY KEY, NomCommerce TEXT, Adresse TEXT, Telephone TEXT, Devise TEXT, LogoChemin TEXT);
        INSERT OR IGNORE INTO Parametres (Id, NomCommerce, Adresse, Telephone, Devise) VALUES (1, 'QuinkGest', '', '', 'F');
        """;
}

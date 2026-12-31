using System.Globalization;
using Microsoft.Data.Sqlite;

namespace QuinkGest.Licences;

/// <summary>Licence enregistrée sur l'appareil ; le code signé est revérifié à chaque lecture.</summary>
public sealed record LigneLicence(string Numero, DateOnly DebutEssai, DateOnly DerniereDateVue, string? Code);

/// <summary>Base licence.db, distincte des données : elle sert aussi quand l'appareil travaille sur la base du PC.</summary>
public sealed class StockLicence
{
    private const string FormatDate = "yyyy-MM-dd";
    private readonly string _chaine;

    public StockLicence(string fichier)
    {
        _chaine = new SqliteConnectionStringBuilder { DataSource = fichier, Pooling = false }.ConnectionString;
        Executer("""
            CREATE TABLE IF NOT EXISTS Licence (
                Id INTEGER PRIMARY KEY CHECK (Id = 1), Numero TEXT NOT NULL, DebutEssai TEXT NOT NULL,
                DerniereDateVue TEXT NOT NULL, Code TEXT NULL);
            CREATE TABLE IF NOT EXISTS CodesUtilises (Id TEXT PRIMARY KEY, UtiliseLe TEXT NOT NULL);
            """);
    }

    public LigneLicence? Lire()
    {
        using var cx = Ouvrir();
        using var c = Commande(cx, "SELECT Numero, DebutEssai, DerniereDateVue, Code FROM Licence WHERE Id = 1");
        using var l = c.ExecuteReader();
        return l.Read() ? new(l.GetString(0), Jour(l.GetString(1)), Jour(l.GetString(2)), l.IsDBNull(3) ? null : l.GetString(3)) : null;
    }

    public void Creer(string numero, DateOnly jour) => Executer(
        "INSERT OR IGNORE INTO Licence (Id, Numero, DebutEssai, DerniereDateVue) VALUES (1, @n, @j, @j)", ("@n", numero), ("@j", Texte(jour)));

    public void MarquerVue(DateOnly jour) => Executer("UPDATE Licence SET DerniereDateVue = @j WHERE Id = 1", ("@j", Texte(jour)));

    public bool DejaUtilise(string id)
    {
        using var cx = Ouvrir();
        using var c = Commande(cx, "SELECT COUNT(*) FROM CodesUtilises WHERE Id = @id", ("@id", id));
        return Convert.ToInt64(c.ExecuteScalar()) > 0;
    }

    public void Activer(CodeLicence code, string texte, DateOnly jour)
    {
        using var cx = Ouvrir();
        using var tx = cx.BeginTransaction();
        using (var c = Commande(cx, "INSERT OR IGNORE INTO CodesUtilises (Id, UtiliseLe) VALUES (@id, @j)", ("@id", code.Id), ("@j", Texte(jour))))
        {
            c.Transaction = tx;
            c.ExecuteNonQuery();
        }
        using (var c = Commande(cx, "UPDATE Licence SET Numero = @n, Code = @c, DerniereDateVue = @j WHERE Id = 1",
                   ("@n", code.Numero), ("@c", texte), ("@j", Texte(jour))))
        {
            c.Transaction = tx;
            c.ExecuteNonQuery();
        }
        tx.Commit();
    }

    private SqliteConnection Ouvrir()
    {
        var cx = new SqliteConnection(_chaine);
        cx.Open();
        return cx;
    }

    private static SqliteCommand Commande(SqliteConnection cx, string sql, params (string nom, object valeur)[] parametres)
    {
        var c = cx.CreateCommand();
        c.CommandText = sql;
        foreach (var (nom, valeur) in parametres) c.Parameters.AddWithValue(nom, valeur);
        return c;
    }

    private void Executer(string sql, params (string, object)[] parametres)
    {
        using var cx = Ouvrir();
        using var c = Commande(cx, sql, parametres);
        c.ExecuteNonQuery();
    }

    private static string Texte(DateOnly d) => d.ToString(FormatDate, CultureInfo.InvariantCulture);
    private static DateOnly Jour(string s) => DateOnly.ParseExact(s, FormatDate, CultureInfo.InvariantCulture);
}

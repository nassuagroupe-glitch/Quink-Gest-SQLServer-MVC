using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

// Ces types portent volontairement les noms de ceux de Microsoft.Data.SqlClient et sont déclarés dans
// l'espace de noms des repositories : le compilateur les choisit en priorité. Les repositories du PC
// (fichiers liés, non modifiés) fonctionnent ainsi sur SQL Server comme sur la base locale SQLite.
namespace QuinkGest.Models.Repository;

/// <summary>Connexion ouverte, vers le serveur SQL Server ou la base locale.</summary>
public sealed class ConnexionSql(DbConnection connexion) : IDisposable
{
    public SqlCommand CreateCommand() => new(connexion.CreateCommand());
    public DbTransaction BeginTransaction() => connexion.BeginTransaction();
    public void Dispose() => connexion.Dispose();
}

/// <summary>Commande SQL : les requêtes T-SQL sont traduites lorsque la base est locale.</summary>
public sealed class SqlCommand : IDisposable
{
    private readonly DbCommand _commande;
    private string _sql = "";

    public SqlCommand(DbCommand commande)
    {
        _commande = commande;
        Parameters = new ParametresSql(commande);
    }

    public ParametresSql Parameters { get; }

    public string CommandText
    {
        set
        {
            _commande.CommandText = _commande is SqliteCommand ? TraductionSqlite.Traduire(value) : value;
            _sql = value;
        }
    }

    public DbTransaction? Transaction { set => _commande.Transaction = value; }

    public int ExecuteNonQuery() => Verifiee().ExecuteNonQuery();

    // SQLite renvoie les entiers sur 64 bits ; les repositories attendent des int, comme SQL Server.
    public object ExecuteScalar() => Verifiee().ExecuteScalar() switch { long l => (int)l, null => DBNull.Value, var v => v };

    public SqlDataReader ExecuteReader() => new(Verifiee().ExecuteReader());

    /// <summary>Seul passage vers la base : une écriture est refusée si la licence est expirée.</summary>
    private DbCommand Verifiee()
    {
        VerrouLicence.Verifier(_sql);
        return _commande;
    }

    public void Dispose() => _commande.Dispose();
}

public sealed class ParametresSql(DbCommand commande)
{
    public void AddWithValue(string nom, object? valeur)
    {
        var p = commande.CreateParameter();
        p.ParameterName = nom;
        p.Value = valeur ?? DBNull.Value;
        commande.Parameters.Add(p);
    }
}

public sealed class SqlDataReader(DbDataReader lecteur) : IDisposable
{
    public bool Read() => lecteur.Read();
    public int GetOrdinal(string nom) => lecteur.GetOrdinal(nom);
    public int GetInt32(int i) => lecteur.GetInt32(i);
    public double GetDouble(int i) => lecteur.GetDouble(i);
    public DateTime GetDateTime(int i) => lecteur.GetDateTime(i);
    public object this[int i] => lecteur[i];
    public object this[string nom] => lecteur[nom];
    public void Dispose() => lecteur.Dispose();
}

/// <summary>Traduit les quelques tournures T-SQL utilisées par les repositories.</summary>
public static partial class TraductionSqlite
{
    public static string Traduire(string sql)
    {
        if (sql.Contains("OUTPUT INSERTED.Id"))
            sql = sql.Replace("OUTPUT INSERTED.Id", "").TrimEnd().TrimEnd(';') + " RETURNING Id";

        var limite = Limite().Match(sql);
        if (limite.Success)
            sql = Limite().Replace(sql, "SELECT ").TrimEnd().TrimEnd(';') + " LIMIT " + limite.Groups[1].Value;

        sql = SommeOuZero().Replace(sql, "COALESCE(SUM($1), 0.0)");
        sql = sql.Replace("GETDATE()", "datetime('now', 'localtime')");
        sql = CastDate().Replace(sql, "date($1)");
        sql = Mois().Replace(sql, "strftime('%m', $1)");
        sql = Annee().Replace(sql, "strftime('%Y', $1)");
        return sql;
    }

    private const string Argument = @"((?:[^()]|\([^()]*\))*)";

    [GeneratedRegex(@"SELECT\s+TOP\s*\(\s*(@\w+)\s*\)\s*")] private static partial Regex Limite();
    [GeneratedRegex(@"ISNULL\(\s*SUM\((\w+)\)\s*,\s*0\s*\)")] private static partial Regex SommeOuZero();
    [GeneratedRegex(@"CAST\(\s*([\w.]+)\s+AS\s+DATE\s*\)")] private static partial Regex CastDate();
    [GeneratedRegex(@"\bMONTH\(" + Argument + @"\)")] private static partial Regex Mois();
    [GeneratedRegex(@"\bYEAR\(" + Argument + @"\)")] private static partial Regex Annee();
}

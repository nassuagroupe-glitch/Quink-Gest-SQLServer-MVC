using System.Security.Cryptography;
using System.Text;

namespace QuinkGest.Licences;

/// <summary>Numéro « QG-XXXX-XXXX », sans 0, O, 1, I ni L pour être recopié sans erreur.</summary>
public static class NumeroMagasin
{
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <summary>Numéro stable tiré de l'identifiant de l'appareil ; au hasard si cet identifiant est absent.</summary>
    public static string Pour(string? identifiantAppareil)
    {
        var octets = string.IsNullOrWhiteSpace(identifiantAppareil)
            ? RandomNumberGenerator.GetBytes(32)
            : SHA256.HashData(Encoding.UTF8.GetBytes("QuinkGest:" + identifiantAppareil));
        return Former(new string(octets.Take(8).Select(o => Alphabet[o % Alphabet.Length]).ToArray()));
    }

    /// <summary>« qg-ab23 cd45 », « AB23CD45 » → « QG-AB23-CD45 » ; null si le numéro est invalide.</summary>
    public static string? Normaliser(string? saisie)
    {
        if (saisie is null) return null;
        var s = new string(saisie.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (s.Length == 10 && s.StartsWith("QG", StringComparison.Ordinal)) s = s[2..];
        return s.Length == 8 && s.All(Alphabet.Contains) ? Former(s) : null;
    }

    /// <summary>« QG-AB23-CD45 » → « AB23CD45 » (forme stockée dans le code).</summary>
    public static string Compact(string numero) => numero[3..].Replace("-", "");

    private static string Former(string huit) => $"QG-{huit[..4]}-{huit[4..]}";
}

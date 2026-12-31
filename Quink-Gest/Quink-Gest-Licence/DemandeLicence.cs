using System.Globalization;
using System.Text.RegularExpressions;

namespace QuinkGest.Licences;

/// <summary>Message de demande envoyé par le magasin, que le générateur sait relire.</summary>
public sealed partial record DemandeLicence(string? Numero, string? Magasin, DateOnly? Fin)
{
    public static string Composer(string numero, string? magasin, DateOnly? fin) =>
        "Bonjour, je souhaite activer QuinkGest.\n" +
        $"Magasin : {(string.IsNullOrWhiteSpace(magasin) ? "(à compléter)" : magasin.Trim())}\n" +
        $"Numéro : {numero}" +
        (fin is { } f ? $"\nFin en cours : {EtatLicence.Texte(f)}" : "");

    public static DemandeLicence Lire(string? message)
    {
        message ??= "";
        var numero = NumeroMagasin.Normaliser(MotifNumero().Match(message).Value);
        var magasin = MotifMagasin().Match(message).Groups[1].Value.Trim();
        var fin = DateOnly.TryParseExact(MotifFin().Match(message).Groups[1].Value, "dd'/'MM'/'yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateOnly?)null;
        return new(numero, magasin.Length == 0 || magasin.StartsWith('(') ? null : magasin, fin);
    }

    [GeneratedRegex(@"QG[- ]?[0-9A-Z]{4}[- ]?[0-9A-Z]{4}", RegexOptions.IgnoreCase)] private static partial Regex MotifNumero();
    [GeneratedRegex(@"^\s*Magasin\s*:\s*(.+)$", RegexOptions.Multiline | RegexOptions.IgnoreCase)] private static partial Regex MotifMagasin();
    [GeneratedRegex(@"Fin en cours\s*:\s*(\d{2}/\d{2}/\d{4})", RegexOptions.IgnoreCase)] private static partial Regex MotifFin();
}

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace QuinkGest.Licences;

/// <summary>
/// Code d'activation d'un magasin : numéro, nom, formule et date de fin (null : à vie), signés en ECDSA P-256.
/// La fin est fixe : tous les appareils du magasin expirent le même jour et ressaisir le code ne prolonge rien.
/// </summary>
public sealed record CodeLicence(string Numero, string Magasin, Formule Formule, DateOnly EmisLe, DateOnly? Fin, string Id)
{
    public const int TailleNomMax = 60;
    private const byte Version = 1;
    private const int Entete = 1 + 8 + 1 + 2 + 2 + 6 + 1;
    private const int TailleSignature = 64;
    private const ushort SansFin = ushort.MaxValue;
    private const DSASignatureFormat FormatSignature = DSASignatureFormat.IeeeP1363FixedFieldConcatenation;
    private static readonly DateOnly Origine = new(2026, 1, 1);
    private static readonly UTF8Encoding Utf8 = new(false, true);

    /// <summary>Prépare un code ; lève ArgumentException avec un message affichable si une valeur est incorrecte.</summary>
    public static CodeLicence Nouveau(string numero, string magasin, Formule formule, DateOnly emisLe, DateOnly? fin)
    {
        var n = NumeroMagasin.Normaliser(numero) ?? throw new ArgumentException("Numéro invalide : le format attendu est QG-XXXX-XXXX.");
        var nom = (magasin ?? "").Trim();
        if (nom.Length == 0) throw new ArgumentException("Le nom du magasin est obligatoire.");
        if (nom.Any(char.IsControl) || Utf8.GetByteCount(nom) > TailleNomMax)
            throw new ArgumentException("Le nom du magasin est trop long ou contient des caractères non acceptés.");
        if (formule == Formule.AVie != (fin is null)) throw new ArgumentException("La date de fin ne correspond pas à la formule.");
        if (!Encodable(emisLe) || (fin is { } f && (!Encodable(f) || f < emisLe)))
            throw new ArgumentException("La date de fin est déjà passée ou trop lointaine.");
        return new(n, nom, formule, emisLe, fin, Convert.ToHexString(RandomNumberGenerator.GetBytes(6)));
    }

    public string Signer(ECDsa clePrivee)
    {
        var charge = Charge();
        var signature = clePrivee.SignData(charge, HashAlgorithmName.SHA256, FormatSignature);
        return string.Join("-", Base32.Encoder([.. charge, .. signature]).Chunk(5).Select(c => new string(c)));
    }

    /// <summary>Lit une saisie (message entier accepté ; espaces, tirets et casse ignorés) ; null si le format ou la signature est invalide.</summary>
    public static CodeLicence? Lire(string? saisie, ECDsa clePublique)
    {
        saisie ??= "";
        var debut = saisie.LastIndexOf("Code :", StringComparison.OrdinalIgnoreCase);
        if (debut >= 0) saisie = saisie[(debut + 6)..];
        var propre = new string(saisie.ToUpperInvariant().Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());
        if (propre.Length > 400) return null;
        var o = Base32.Decoder(propre);
        if (o is null || o.Length <= Entete + TailleSignature || o[0] != Version) return null;
        var tailleNom = o[Entete - 1];
        if (tailleNom is 0 or > TailleNomMax || o.Length != Entete + tailleNom + TailleSignature) return null;
        var charge = o.AsSpan(0, Entete + tailleNom);
        if (!clePublique.VerifyData(charge, o.AsSpan(charge.Length), HashAlgorithmName.SHA256, FormatSignature)) return null;

        var numero = NumeroMagasin.Normaliser(Encoding.ASCII.GetString(charge.Slice(1, 8)));
        var formule = (Formule)charge[9];
        var fin = BinaryPrimitives.ReadUInt16BigEndian(charge.Slice(12, 2));
        if (numero is null || !Enum.IsDefined(formule) || formule == Formule.AVie != (fin == SansFin)) return null;
        return new(numero, Utf8.GetString(charge[Entete..]), formule,
            Origine.AddDays(BinaryPrimitives.ReadUInt16BigEndian(charge.Slice(10, 2))),
            fin == SansFin ? null : Origine.AddDays(fin), Convert.ToHexString(charge.Slice(14, 6)));
    }

    private byte[] Charge()
    {
        var nom = Utf8.GetBytes(Magasin);
        var b = new byte[Entete + nom.Length];
        b[0] = Version;
        Encoding.ASCII.GetBytes(NumeroMagasin.Compact(Numero)).CopyTo(b, 1);
        b[9] = (byte)Formule;
        BinaryPrimitives.WriteUInt16BigEndian(b.AsSpan(10), Jours(EmisLe));
        BinaryPrimitives.WriteUInt16BigEndian(b.AsSpan(12), Fin is { } f ? Jours(f) : SansFin);
        Convert.FromHexString(Id).CopyTo(b, 14);
        b[Entete - 1] = (byte)nom.Length;
        nom.CopyTo(b, Entete);
        return b;
    }

    private static bool Encodable(DateOnly d) => d >= Origine && d.DayNumber - Origine.DayNumber < SansFin;
    private static ushort Jours(DateOnly d) => (ushort)(d.DayNumber - Origine.DayNumber);
}

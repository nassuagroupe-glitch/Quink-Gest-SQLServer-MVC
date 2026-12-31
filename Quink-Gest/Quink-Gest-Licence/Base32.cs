using System.Text;

namespace QuinkGest.Licences;

/// <summary>Base32 RFC 4648, sans remplissage « = ».</summary>
public static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encoder(ReadOnlySpan<byte> octets)
    {
        var sb = new StringBuilder((octets.Length * 8 + 4) / 5);
        int tampon = 0, bits = 0;
        foreach (var o in octets)
        {
            tampon = (tampon << 8) | o;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(Alphabet[(tampon >> (bits - 5)) & 31]);
                bits -= 5;
            }
            tampon &= (1 << bits) - 1;
        }
        if (bits > 0) sb.Append(Alphabet[(tampon << (5 - bits)) & 31]);
        return sb.ToString();
    }

    /// <returns>null si un caractère n'appartient pas à l'alphabet.</returns>
    public static byte[]? Decoder(string texte)
    {
        var r = new List<byte>(texte.Length * 5 / 8);
        int tampon = 0, bits = 0;
        foreach (var c in texte)
        {
            var v = Alphabet.IndexOf(c);
            if (v < 0) return null;
            tampon = (tampon << 5) | v;
            bits += 5;
            if (bits >= 8)
            {
                r.Add((byte)(tampon >> (bits - 8)));
                bits -= 8;
            }
            tampon &= (1 << bits) - 1;
        }
        return r.ToArray();
    }
}

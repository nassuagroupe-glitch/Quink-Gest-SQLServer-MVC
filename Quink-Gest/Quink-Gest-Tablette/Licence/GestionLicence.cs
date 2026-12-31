using System.Security.Cryptography;

namespace QuinkGest.Licences;

/// <summary>Résultat de la lecture d'un code : un refus, ou un code prêt à être activé.</summary>
public sealed record ExamenCode(string? Refus, CodeLicence? Code, bool AutreMagasin);

/// <summary>Essai de 35 jours puis licence du magasin, sans serveur.</summary>
public sealed class GestionLicence
{
    private readonly object _verrou = new();
    private readonly StockLicence _stock;
    private readonly TimeProvider _horloge;
    private readonly ECDsa _clePublique = ECDsa.Create();
    private LigneLicence _ligne;
    private CodeLicence? _code;

    public GestionLicence(StockLicence stock, string? identifiantAppareil, TimeProvider horloge, string clePublique)
    {
        _stock = stock;
        _horloge = horloge;
        _clePublique.ImportSubjectPublicKeyInfo(Convert.FromBase64String(clePublique), out _);
        if (stock.Lire() is null) stock.Creer(NumeroMagasin.Pour(identifiantAppareil), DateHorloge);
        _ligne = null!;
        Relire();
    }

    private DateOnly DateHorloge => DateOnly.FromDateTime(_horloge.GetLocalNow().DateTime);

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private void Relire()
    {
        _ligne = _stock.Lire()!;
        _code = _ligne.Code is null ? null : CodeLicence.Lire(_ligne.Code, _clePublique);
    }

    /// <summary>Un recul de l'horloge ne rend pas de jours : la dernière date vue l'emporte.</summary>
    private DateOnly Aujourdhui()
    {
        var jour = Max(DateHorloge, _ligne.DerniereDateVue);
        if (jour > _ligne.DerniereDateVue)
        {
            _stock.MarquerVue(jour);
            _ligne = _ligne with { DerniereDateVue = jour };
        }
        return jour;
    }

    public EtatLicence Etat()
    {
        lock (_verrou) return EtatLicence.Calculer(_ligne.Numero, _ligne.DebutEssai, _code, Aujourdhui());
    }

    /// <summary>Date de référence pour un code : un code neuf corrige une horloge avancée par erreur.</summary>
    private DateOnly DatePour(CodeLicence code) =>
        _stock.DejaUtilise(code.Id) ? Aujourdhui() : Max(code.EmisLe, DateHorloge);

    public ExamenCode Examiner(string? saisie)
    {
        lock (_verrou)
        {
            var code = CodeLicence.Lire(saisie, _clePublique);
            if (code is null) return new("Code invalide. Copiez le code en entier, tel que vous l'avez reçu.", null, false);
            if (code.Id == _code?.Id) return new("Ce code est déjà actif sur cet appareil.", null, false);
            if (code.Fin < DatePour(code)) return new("Ce code est déjà expiré.", null, false);
            var memeMagasin = code.Numero == _ligne.Numero;
            if (memeMagasin && _code is not null && code.Fin is { } fin && (_code.Fin is null || fin < _code.Fin))
                return new("Une licence plus longue est déjà active.", null, false);
            return new(null, code, !memeMagasin);
        }
    }

    /// <summary>Active un code déjà examiné ; l'appareil prend le numéro et le nom du magasin.</summary>
    public (bool succes, string message) Activer(string? saisie)
    {
        lock (_verrou)
        {
            var examen = Examiner(saisie);
            if (examen.Code is null) return (false, examen.Refus!);
            _stock.Activer(examen.Code, saisie!, DatePour(examen.Code));
            Relire();
            return (true, $"{Etat().Resume}\nMagasin : {examen.Code.Magasin}");
        }
    }
}

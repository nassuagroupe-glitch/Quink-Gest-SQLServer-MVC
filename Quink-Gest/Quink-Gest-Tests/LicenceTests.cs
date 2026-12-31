using System.Security.Cryptography;
using QuinkGest.Generateur;
using QuinkGest.Licences;
using Xunit;

namespace QuinkGest.Tests;

public sealed class Horloge(DateOnly jour) : TimeProvider
{
    public DateOnly Jour { get; set; } = jour;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(Jour.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
}

public sealed class LicenceTests : IDisposable
{
    private static readonly DateOnly J1 = new(2027, 1, 10);
    private readonly string _dossier = Directory.CreateTempSubdirectory("quinkgest-").FullName;
    private readonly ECDsa _cle = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly Horloge _horloge = new(J1);
    private string Publique => Convert.ToBase64String(_cle.ExportSubjectPublicKeyInfo());

    public void Dispose() => Directory.Delete(_dossier, true);

    private GestionLicence Appareil(string id = "tel-1") =>
        new(new StockLicence(Path.Combine(_dossier, id + ".db")), id, _horloge, Publique);

    private string Code(string numero, DateOnly? fin, string magasin = "Quincaillerie Émeraude", DateOnly? emis = null) =>
        CodeLicence.Nouveau(numero, magasin, fin is null ? Formule.AVie : Formule.UnAn, emis ?? _horloge.Jour, fin).Signer(_cle);

    [Fact]
    public void Code_aller_retour()
    {
        var c = CodeLicence.Nouveau("qg-ab23 cd45", " Quincaillerie Émeraude ", Formule.TroisAns, J1, J1.AddYears(3));
        var texte = c.Signer(_cle);
        Assert.Equal(c, CodeLicence.Lire(texte, _cle));
        Assert.Equal(c, CodeLicence.Lire("  " + texte.Replace("-", " \n").ToLowerInvariant(), _cle));
        Assert.Equal("QG-AB23-CD45", c.Numero);
        Assert.Equal("Quincaillerie Émeraude", c.Magasin);
    }

    [Fact]
    public void Code_altere_ou_autre_cle_refuse()
    {
        var texte = Code("QG-AB23-CD45", null);
        for (var i = 0; i < texte.Length - 2; i++) // le dernier caractère porte des bits de remplissage
        {
            if (texte[i] == '-') continue;
            var faux = texte[..i] + (texte[i] == 'A' ? 'B' : 'A') + texte[(i + 1)..];
            Assert.Null(CodeLicence.Lire(faux, _cle));
        }
        using var autre = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Assert.Null(CodeLicence.Lire(texte, autre));
        foreach (var s in new[] { null, "", "bonjour", "é", texte[..^10], texte + "AAAAA", new string('A', 5000) })
            Assert.Null(CodeLicence.Lire(s, _cle));
    }

    [Theory]
    [InlineData("QG-AB23", "X")]
    [InlineData("QG-AB23-CD4O", "X")]
    [InlineData("QG-AB23-CD45", "  ")]
    [InlineData("QG-AB23-CD45", "a\nb")]
    [InlineData("QG-AB23-CD45", "1234567890123456789012345678901234567890123456789012345678901")]
    public void Emission_refuse_les_saisies_incorrectes(string numero, string magasin) =>
        Assert.Throws<ArgumentException>(() => CodeLicence.Nouveau(numero, magasin, Formule.AVie, J1, null));

    [Fact]
    public void Tarifs_et_durees()
    {
        Assert.Equal(new[] { 25_000, 50_000, 100_000 }, Tarifs.Toutes.Select(Tarifs.Prix));
        Assert.Equal(new DateOnly(2028, 1, 9), Tarifs.DernierJour(Formule.UnAn, J1));
        Assert.Equal(new DateOnly(2030, 1, 9), Tarifs.DernierJour(Formule.TroisAns, J1));
        Assert.Null(Tarifs.DernierJour(Formule.AVie, J1));
        Assert.Equal(new DateOnly(2029, 2, 28), Tarifs.DernierJour(Formule.UnAn, new(2028, 2, 29)));
        Assert.Equal(new DateOnly(2028, 2, 29), Tarifs.DernierJour(Formule.UnAn, new(2027, 3, 1)));
    }

    [Theory]
    [InlineData(1, StatutLicence.Essai, 35, false)]
    [InlineData(28, StatutLicence.Essai, 8, false)]
    [InlineData(29, StatutLicence.Essai, 7, true)]
    [InlineData(35, StatutLicence.Essai, 1, true)]
    [InlineData(36, StatutLicence.Expiree, 0, false)]
    public void Essai_de_35_jours(int jour, StatutLicence statut, int restants, bool proche)
    {
        Appareil();
        _horloge.Jour = J1.AddDays(jour - 1);
        var e = Appareil().Etat();
        Assert.Equal((statut, restants, proche), (e.Statut, e.JoursRestants, e.FinProche));
        Assert.Equal(statut != StatutLicence.Expiree, e.PermetEcriture);
    }

    [Fact]
    public void Reculer_la_date_ne_rend_pas_de_jours()
    {
        var a = Appareil();
        _horloge.Jour = J1.AddDays(40);
        Assert.False(a.Etat().PermetEcriture);
        _horloge.Jour = J1;
        Assert.False(a.Etat().PermetEcriture);
        Assert.False(Appareil().Etat().PermetEcriture);
    }

    [Fact]
    public void Un_code_neuf_debloque_une_date_avancee_par_erreur()
    {
        var a = Appareil();
        var fin = J1.AddYears(1);
        var premier = Code(a.Etat().Numero, fin);
        Assert.True(a.Activer(premier).succes);
        _horloge.Jour = J1.AddYears(9);
        Assert.False(a.Etat().PermetEcriture);
        _horloge.Jour = J1.AddDays(3);
        Assert.False(a.Activer(premier).succes);
        Assert.False(a.Etat().PermetEcriture);
        Assert.True(a.Activer(Code(a.Etat().Numero, fin)).succes);
        Assert.True(Appareil().Etat().PermetEcriture);
    }

    [Fact]
    public void Un_meme_code_sert_a_tout_le_magasin_avec_la_meme_fin()
    {
        var a = Appareil("tel-1");
        var b = Appareil("tel-2");
        Assert.NotEqual(a.Etat().Numero, b.Etat().Numero);
        var code = Code(a.Etat().Numero, J1.AddYears(1));
        Assert.False(a.Examiner(code).AutreMagasin);
        a.Activer(code);
        _horloge.Jour = J1.AddDays(100);
        Assert.True(b.Examiner(code).AutreMagasin);
        Assert.True(b.Activer(code).succes);
        Assert.Equal(a.Etat(), Appareil("tel-2").Etat());
        Assert.Equal("Quincaillerie Émeraude", b.Etat().Magasin);
    }

    [Fact]
    public void Ressaisir_ou_raccourcir_est_refuse()
    {
        var a = Appareil();
        var n = a.Etat().Numero;
        var code = Code(n, J1.AddYears(1));
        a.Activer(code);
        Assert.Contains("déjà actif", a.Activer(code).message);
        Assert.Contains("plus longue", a.Activer(Code(n, J1.AddMonths(2))).message);
        Assert.True(a.Activer(Code(n, null)).succes);
        Assert.Equal(StatutLicence.AVie, a.Etat().Statut);
        Assert.Contains("plus longue", a.Activer(Code(n, J1.AddYears(3))).message);
        _horloge.Jour = J1.AddYears(50);
        Assert.True(a.Etat().PermetEcriture);
    }

    [Fact]
    public void Code_expire_refuse_et_reinstallation_sans_prolongation()
    {
        var code = Code(Appareil().Etat().Numero, J1.AddYears(1));
        Appareil().Activer(code);
        File.Delete(Path.Combine(_dossier, "tel-1.db"));
        _horloge.Jour = J1.AddDays(200);
        var neuf = Appareil();
        Assert.True(neuf.Activer(code).succes);
        Assert.False(neuf.Examiner(code).AutreMagasin);
        Assert.Equal(J1.AddYears(1), neuf.Etat().Fin);
        _horloge.Jour = J1.AddYears(1).AddDays(1);
        Assert.False(neuf.Etat().PermetEcriture);
        Assert.Contains("expiré", Appareil("tel-3").Activer(code).message);
    }

    [Fact]
    public void Demande_WhatsApp_relue()
    {
        var m = DemandeLicence.Composer("QG-AB23-CD45", "Chez Awa", new DateOnly(2027, 2, 13));
        Assert.Equal(new DemandeLicence("QG-AB23-CD45", "Chez Awa", new DateOnly(2027, 2, 13)), DemandeLicence.Lire(m.Replace("\n", "\r\n")));
        Assert.Equal(new DemandeLicence("QG-AB23-CD45", null, null), DemandeLicence.Lire(DemandeLicence.Composer("QG-AB23-CD45", "", null)));
        Assert.Equal(new DemandeLicence(null, null, null), DemandeLicence.Lire("bonjour"));
    }

    [Fact]
    public void Generateur_emission_renouvellement_reemission()
    {
        var coffre = CoffreCles.OuvrirOuCreer(_dossier);
        Assert.Equal(coffre.ClePublique, CoffreCles.OuvrirOuCreer(_dossier).ClePublique);
        var e = new Emetteur(coffre, new Historique(_dossier), _horloge);
        var essai = J1.AddDays(34);
        Assert.Equal(J1, e.DebutPropose("QG-AB23-CD45", null));
        Assert.Equal(J1, e.DebutPropose("QG-AB23-CD45", J1.AddDays(-5)));
        var debut = e.DebutPropose("QG-AB23-CD45", essai);
        Assert.Equal(essai.AddDays(1), debut);
        var v = e.Emettre("QG-AB23-CD45", "Chez; \"Awa\"", Formule.UnAn, debut);
        Assert.Equal(v.Fin!.Value.AddDays(1), e.DebutPropose("qgab23cd45", null));
        var r = e.Reemettre(v);
        Assert.Equal((0, v.Fin), (r.Prix, r.Fin));
        Assert.NotEqual(v.Id, r.Id);
        Assert.Equal(new[] { r, v }, new Historique(_dossier).Recentes);

        using var pub = ECDsa.Create();
        pub.ImportSubjectPublicKeyInfo(Convert.FromBase64String(coffre.ClePublique), out _);
        Assert.Equal(v.Id, CodeLicence.Lire(Emetteur.Reponse(v), pub)!.Id); // message entier collé
        Assert.Equal(2, Directory.GetFiles(coffre.Sauvegarder(_dossier)).Length);

        File.Delete(Path.Combine(_dossier, CoffreCles.NomFichier));
        Assert.Throws<InvalidDataException>(() => CoffreCles.OuvrirOuCreer(_dossier));
    }
}

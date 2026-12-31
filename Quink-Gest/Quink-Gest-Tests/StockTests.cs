using QuinkGest.Controllers;
using QuinkGest.Models;
using QuinkGest.Models.Database;
using Xunit;

namespace QuinkGest.Tests;

// Même collection que VerrouTests : la base et le verrou sont partagés par toute l'application.
[Collection("Base")]
public sealed class StockTests : IDisposable
{
    private readonly string _fichier = Path.Combine(Path.GetTempPath(), $"quinkgest-{Guid.NewGuid():N}.db");
    private readonly ProduitController _produits = new();
    private readonly VenteController _ventes = new();

    public StockTests()
    {
        DatabaseHelper.ConfigurerBaseLocale(_fichier);
        foreach (var nom in new[] { "Marteau", "Clou" })
            Assert.True(_produits.AjouterProduit(new Produit { Nom = nom, Reference = nom, Unite = "piece", PrixVente = 100, QuantiteStock = 10 }).succes);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_fichier);
    }

    private Produit Produit(string nom) => _produits.ChargerTousLesProduits().Single(p => p.Nom == nom);

    [Fact]
    public void Le_panier_ne_depasse_pas_le_stock_en_plusieurs_ajouts()
    {
        Assert.True(_ventes.AjouterAuPanier(Produit("Marteau"), 6).succes);
        var refus = _ventes.AjouterAuPanier(Produit("Marteau"), 6);
        Assert.False(refus.succes);
        Assert.Contains("déjà 6 dans le panier", refus.message);
        Assert.True(_ventes.AjouterAuPanier(Produit("Marteau"), 4).succes);
        Assert.True(_ventes.AjouterAuPanier(Produit("Clou"), 10).succes); // chaque produit est compté à part
        Assert.True(_ventes.ValiderVente("Client comptoir", null, "Espèces", "G").succes);
        Assert.Equal(0, Produit("Marteau").QuantiteStock);
    }

    [Fact]
    public void Les_quantites_decimales_epuisent_exactement_le_stock()
    {
        for (var i = 0; i < 100; i++) Assert.True(_ventes.AjouterAuPanier(Produit("Clou"), 0.1).succes, $"ajout {i}");
        Assert.False(_ventes.AjouterAuPanier(Produit("Clou"), 0.1).succes);
    }

    [Fact]
    public void Des_ventes_dans_la_meme_seconde_ont_des_numeros_differents()
    {
        for (var i = 0; i < 5; i++)
        {
            _ventes.AjouterAuPanier(Produit("Clou"), 1);
            var r = _ventes.ValiderVente("Client comptoir", null, "Espèces", "G");
            Assert.True(r.succes, r.message);
        }
        Assert.Equal(5, _ventes.HistoriqueDuJour().Select(v => v.Numero).Distinct().Count());
        Assert.Equal(5, Produit("Clou").QuantiteStock);
    }

    [Fact]
    public void Un_stock_vendu_entre_temps_bloque_la_validation()
    {
        _ventes.AjouterAuPanier(Produit("Marteau"), 8);
        var autre = new VenteController(); // autre appareil sur la même base
        autre.AjouterAuPanier(Produit("Marteau"), 5);
        Assert.True(autre.ValiderVente("Client comptoir", null, "Espèces", "B").succes);

        var r = _ventes.ValiderVente("Client comptoir", null, "Espèces", "G");
        Assert.False(r.succes);
        Assert.Contains("Stock insuffisant pour Marteau", r.message);
        Assert.Single(_ventes.Panier);
        Assert.Equal(5, Produit("Marteau").QuantiteStock);
        Assert.Single(_ventes.HistoriqueDuJour());

        _ventes.ViderPanier();
        Assert.True(_ventes.AjouterAuPanier(Produit("Marteau"), 5).succes);
    }
}

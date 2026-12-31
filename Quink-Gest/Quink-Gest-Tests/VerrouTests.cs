using QuinkGest.Controllers;
using QuinkGest.Licences;
using QuinkGest.Models;
using QuinkGest.Models.Database;
using QuinkGest.Models.Repository;
using QuinkGest.Tablette.Donnees;
using Xunit;

namespace QuinkGest.Tests;

[Collection("Base")]
public class VerrouTests
{
    [Fact]
    public void Licence_expiree_tout_se_lit_rien_ne_s_ecrit()
    {
        var fichier = Path.Combine(Path.GetTempPath(), $"quinkgest-{Guid.NewGuid():N}.db");
        try
        {
            VerrouLicence.EcriturePermise = () => true;
            DatabaseHelper.ConfigurerBaseLocale(fichier);
            var (produits, clients, fournisseurs, depenses, parametres, ventes) =
                (new ProduitController(), new ClientController(), new FournisseurController(), new DepenseController(), new ParametreController(), new VenteController());
            Assert.True(ProduitsExemple.Charger().succes);
            Assert.True(clients.AjouterClient(new Client { Nom = "Awa" }).succes);
            Assert.True(fournisseurs.AjouterFournisseur(new Fournisseur { Nom = "F" }).succes);
            Assert.True(depenses.AjouterDepense(new Depense { Description = "Loyer", Montant = 10, Categorie = "Loyer" }).succes);
            Assert.True(parametres.CreerUtilisateur("gerant1", "secret12", "G", "gerant").succes);
            Assert.True(parametres.CreerUtilisateur("vendeur1", "secret12", "V", "vendeur").succes);
            var produit = produits.ChargerTousLesProduits().First(p => p.QuantiteStock > 10);
            var client = clients.ChargerTousLesClients().Single();
            ventes.AjouterAuPanier(produit, 1);
            Assert.True(ventes.ValiderVente(client.Nom, client.Id, "Crédit", "G").succes);
            var credit = ventes.CreditsEnCours().Single();
            ventes.AjouterAuPanier(produit, 1);
            var avant = Empreinte(fichier);

            VerrouLicence.EcriturePermise = () => false;
            var ecritures = new Dictionary<string, Func<(bool succes, string message)>>
            {
                ["AjouterProduit"] = () => produits.AjouterProduit(new Produit { Nom = "X", Reference = "X", PrixVente = 5 }),
                ["ModifierProduit"] = () => produits.ModifierProduit(produit),
                ["SupprimerProduit"] = () => produits.SupprimerProduit(produits.ChargerTousLesProduits().Last().Id),
                ["Reapprovisionner"] = () => produits.Reapprovisionner(produit.Id, 5, 1),
                ["AjouterClient"] = () => clients.AjouterClient(new Client { Nom = "B" }),
                ["ModifierClient"] = () => clients.ModifierClient(client),
                ["SupprimerClient"] = () => clients.SupprimerClient(client.Id),
                ["AjouterFournisseur"] = () => fournisseurs.AjouterFournisseur(new Fournisseur { Nom = "G" }),
                ["AjouterDepense"] = () => depenses.AjouterDepense(new Depense { Description = "D", Montant = 1, Categorie = "Loyer" }),
                ["SupprimerDepense"] = () => depenses.SupprimerDepense(1),
                ["EnregistrerParametres"] = () => parametres.EnregistrerParametres(new Parametre { NomCommerce = "Z" }),
                ["CreerUtilisateur"] = () => parametres.CreerUtilisateur("autre1", "secret12", "A", "vendeur"),
                ["SupprimerUtilisateur"] = () => parametres.SupprimerUtilisateur(2, 1),
                ["ValiderVente"] = () => { var r = ventes.ValiderVente("Client comptoir", null, "Espèces", "G"); return (r.succes, r.message); },
                ["MarquerRelance"] = () => ventes.MarquerRelance(credit.Id),
                ["EnregistrerPaiementCredit"] = () => ventes.EnregistrerPaiementCredit(credit.Id, 1, credit.Solde)
            };
            foreach (var (nom, ecrire) in ecritures)
            {
                var r = Tenter(ecrire);
                Assert.False(r.succes, nom);
                Assert.True(r.message.Contains(EtatLicence.MessageExpiree), $"{nom} : {r.message}");
            }
            Assert.Equal(avant, Empreinte(fichier));

            // Consultation et connexion restent possibles.
            Assert.Equal(50, produits.ChargerTousLesProduits().Count);
            produits.ChargerProduitsEnAlerte();
            Assert.Single(ventes.HistoriqueDuJour());
            Assert.Single(ventes.CreditsEnCours());
            Assert.NotNull(new TableauDeBordController().Charger());
            Assert.True(new AuthController().Connecter("gerant1", "secret12").succes);

            // Le premier compte peut toujours être créé, puis le verrou revient.
            Assert.True(VerrouLicence.SansVerrou(() => parametres.CreerUtilisateur("premier1", "secret12", "P", "gerant")).succes);
            Assert.False(Tenter(() => clients.AjouterClient(new Client { Nom = "C" })).succes);

            VerrouLicence.EcriturePermise = () => true;
            Thread.Sleep(1100); // le numéro de vente est à la seconde près
            var reprise = ventes.ValiderVente("Client comptoir", null, "Espèces", "G"); // panier conservé
            Assert.True(reprise.succes, reprise.message);
        }
        finally
        {
            VerrouLicence.EcriturePermise = () => true;
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(fichier);
        }
    }

    private static (bool succes, string message) Tenter(Func<(bool, string)> action)
    {
        try { return action(); }
        catch (Exception ex) { return (false, ex.Message); }
    }

    private static string Empreinte(string fichier)
    {
        using var cx = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={fichier}");
        cx.Open();
        using var c = cx.CreateCommand();
        c.CommandText = "SELECT (SELECT COUNT(*) FROM Produits)||'|'||(SELECT SUM(QuantiteStock) FROM Produits)||'|'||(SELECT COUNT(*) FROM Clients)||'|'||(SELECT COUNT(*) FROM Ventes)||'|'||(SELECT SUM(MontantPaye) FROM Ventes)||'|'||(SELECT COUNT(*) FROM Utilisateurs)||'|'||(SELECT COUNT(*) FROM Depenses)||'|'||(SELECT COUNT(*) FROM MouvementsStock)||'|'||(SELECT NomCommerce FROM Parametres)";
        return (string)c.ExecuteScalar()!;
    }
}

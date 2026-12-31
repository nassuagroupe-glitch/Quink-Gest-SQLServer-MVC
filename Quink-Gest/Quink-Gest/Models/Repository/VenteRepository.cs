using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using QuinkGest.Models.Database;

namespace QuinkGest.Models.Repository
{
    /// <summary>Le stock ne suffit plus au moment de valider : rien n'a été enregistré.</summary>
    public class StockInsuffisantException : Exception
    {
        public StockInsuffisantException(string message) : base(message) { }
    }

    /// <summary>Une autre vente porte déjà ce numéro : rien n'a été enregistré.</summary>
    public class NumeroDejaPrisException : Exception
    {
        public NumeroDejaPrisException(string numero, Exception cause)
            : base($"Le numéro de vente {numero} est déjà utilisé. Validez de nouveau : le panier est conservé.", cause) { }
    }

    public class VenteRepository
    {
        /// <summary>Écart d'arrondi admis sur les quantités décimales (0,1 + 0,2…).</summary>
        public const double ToleranceStock = 0.000001;

        /// <summary>
        /// Enregistre la vente, ses lignes, la baisse du stock et les mouvements dans une transaction unique :
        /// tout est enregistré, ou rien.
        /// </summary>
        public int Enregistrer(Vente vente)
        {
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var transaction = connexion.BeginTransaction();
            var enteteEnregistre = false;
            try
            {
                // Le stock d'abord, toujours dans l'ordre des produits : deux postes qui vendent
                // en même temps s'attendent au lieu de se bloquer mutuellement.
                foreach (var groupe in vente.Lignes.GroupBy(l => l.ProduitId).OrderBy(g => g.Key))
                {
                    using var commandeStock = connexion.CreateCommand();
                    commandeStock.Transaction = transaction;
                    commandeStock.CommandText = @"
                        UPDATE Produits SET QuantiteStock = ROUND(QuantiteStock - @quantite, 6), DateModification = @date
                        WHERE Id = @id AND QuantiteStock + @tolerance >= @quantite";
                    commandeStock.Parameters.AddWithValue("@quantite", groupe.Sum(l => l.Quantite));
                    commandeStock.Parameters.AddWithValue("@date", DateTime.Now);
                    commandeStock.Parameters.AddWithValue("@id", groupe.Key);
                    commandeStock.Parameters.AddWithValue("@tolerance", ToleranceStock);
                    if (commandeStock.ExecuteNonQuery() > 0) continue;

                    using var commandeReste = connexion.CreateCommand();
                    commandeReste.Transaction = transaction;
                    commandeReste.CommandText = "SELECT QuantiteStock FROM Produits WHERE Id = @id";
                    commandeReste.Parameters.AddWithValue("@id", groupe.Key);
                    var reste = commandeReste.ExecuteScalar();
                    var ligne = groupe.First();
                    throw new StockInsuffisantException(reste is null or DBNull
                        ? $"{ligne.NomProduit} n'existe plus. Videz le panier et recommencez sans ce produit."
                        : $"Stock insuffisant pour {ligne.NomProduit} (disponible : {Convert.ToDouble(reste)} {ligne.Unite}). " +
                          "La vente n'est pas enregistrée : videz le panier et corrigez la quantité.");
                }

                using var commandeVente = connexion.CreateCommand();
                commandeVente.Transaction = transaction;
                commandeVente.CommandText = @"
                    INSERT INTO Ventes (Numero, ClientId, ClientNom, MontantTotal, MontantPaye, ModePaiement, VendeurNom, DateVente)
                    OUTPUT INSERTED.Id
                    VALUES (@numero, @clientId, @clientNom, @montantTotal, @montantPaye, @modePaiement, @vendeurNom, @dateVente);";
                commandeVente.Parameters.AddWithValue("@numero", vente.Numero);
                commandeVente.Parameters.AddWithValue("@clientId", (object?)vente.ClientId ?? DBNull.Value);
                commandeVente.Parameters.AddWithValue("@clientNom", vente.ClientNom);
                commandeVente.Parameters.AddWithValue("@montantTotal", vente.MontantTotal);
                commandeVente.Parameters.AddWithValue("@montantPaye", vente.MontantPaye);
                commandeVente.Parameters.AddWithValue("@modePaiement", vente.ModePaiement);
                commandeVente.Parameters.AddWithValue("@vendeurNom", vente.VendeurNom);
                commandeVente.Parameters.AddWithValue("@dateVente", vente.DateVente);
                var venteId = (int)commandeVente.ExecuteScalar();
                enteteEnregistre = true;

                foreach (var ligne in vente.Lignes)
                {
                    using var commandeLigne = connexion.CreateCommand();
                    commandeLigne.Transaction = transaction;
                    commandeLigne.CommandText = @"
                        INSERT INTO LignesVente (VenteId, ProduitId, NomProduit, Unite, Quantite, PrixUnitaire)
                        VALUES (@venteId, @produitId, @nomProduit, @unite, @quantite, @prixUnitaire)";
                    commandeLigne.Parameters.AddWithValue("@venteId", venteId);
                    commandeLigne.Parameters.AddWithValue("@produitId", ligne.ProduitId);
                    commandeLigne.Parameters.AddWithValue("@nomProduit", ligne.NomProduit);
                    commandeLigne.Parameters.AddWithValue("@unite", ligne.Unite);
                    commandeLigne.Parameters.AddWithValue("@quantite", ligne.Quantite);
                    commandeLigne.Parameters.AddWithValue("@prixUnitaire", ligne.PrixUnitaire);
                    commandeLigne.ExecuteNonQuery();

                    using var commandeMouvement = connexion.CreateCommand();
                    commandeMouvement.Transaction = transaction;
                    commandeMouvement.CommandText = @"
                        INSERT INTO MouvementsStock (ProduitId, Type, Quantite, Motif, FournisseurId, Date)
                        VALUES (@produitId, @type, @quantite, @motif, NULL, @date)";
                    commandeMouvement.Parameters.AddWithValue("@produitId", ligne.ProduitId);
                    commandeMouvement.Parameters.AddWithValue("@type", MouvementStock.TYPE_SORTIE);
                    commandeMouvement.Parameters.AddWithValue("@quantite", ligne.Quantite);
                    commandeMouvement.Parameters.AddWithValue("@motif", $"Vente {vente.Numero}");
                    commandeMouvement.Parameters.AddWithValue("@date", DateTime.Now);
                    commandeMouvement.ExecuteNonQuery();
                }

                transaction.Commit();
                return venteId;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                // Seulement si l'en-tête a été refusé : après une panne plus tardive, recommencer
                // sous un autre numéro pourrait enregistrer la vente deux fois.
                if (!enteteEnregistre && ex is not StockInsuffisantException && NumeroExiste(vente.Numero))
                    throw new NumeroDejaPrisException(vente.Numero, ex);
                throw;
            }
        }

        private static bool NumeroExiste(string numero)
        {
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = "SELECT COUNT(*) FROM Ventes WHERE Numero = @numero";
            commande.Parameters.AddWithValue("@numero", numero);
            return Convert.ToInt32(commande.ExecuteScalar()) > 0;
        }

        public List<Vente> ListerParPeriode(DateTime debut, DateTime fin)
        {
            var liste = new List<Vente>();
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = @"SELECT * FROM Ventes
                WHERE DateVente >= @debut AND DateVente <= @fin ORDER BY DateVente DESC";
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            using var lecteur = commande.ExecuteReader();
            while (lecteur.Read())
                liste.Add(LireVente(lecteur));
            return liste;
        }

        public double TotalVenduAujourdhui()
        {
            var debut = DateTime.Today;
            var fin = debut.AddDays(1).AddSeconds(-1);
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = @"SELECT ISNULL(SUM(MontantTotal), 0) FROM Ventes
                WHERE DateVente >= @debut AND DateVente <= @fin";
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            return Convert.ToDouble(commande.ExecuteScalar());
        }

        /// <summary>Chiffre d'affaires et nombre de ventes par jour calendaire sur la période.</summary>
        public List<(DateTime jour, double total, int nombre)> TotauxParJour(DateTime debut, DateTime fin)
        {
            var liste = new List<(DateTime, double, int)>();
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = @"SELECT CAST(DateVente AS DATE) AS Jour, SUM(MontantTotal) AS Total, COUNT(*) AS Nombre
                FROM Ventes WHERE DateVente >= @debut AND DateVente < @fin
                GROUP BY CAST(DateVente AS DATE) ORDER BY Jour";
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            using var lecteur = commande.ExecuteReader();
            while (lecteur.Read())
                liste.Add((lecteur.GetDateTime(0), Convert.ToDouble(lecteur[1]), lecteur.GetInt32(2)));
            return liste;
        }

        /// <summary>Produits les plus vendus (en montant) sur la période.</summary>
        public List<(string produit, string unite, double quantite, double montant)> MeilleuresVentes(DateTime debut, DateTime fin, int nombre)
        {
            var liste = new List<(string, string, double, double)>();
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = @"SELECT TOP (@nombre) l.NomProduit, MAX(l.Unite) AS Unite,
                    SUM(l.Quantite) AS Quantite, SUM(l.Quantite * l.PrixUnitaire) AS Montant
                FROM LignesVente l INNER JOIN Ventes v ON v.Id = l.VenteId
                WHERE v.DateVente >= @debut AND v.DateVente < @fin
                GROUP BY l.NomProduit ORDER BY Montant DESC";
            commande.Parameters.AddWithValue("@nombre", nombre);
            commande.Parameters.AddWithValue("@debut", debut);
            commande.Parameters.AddWithValue("@fin", fin);
            using var lecteur = commande.ExecuteReader();
            while (lecteur.Read())
                liste.Add((lecteur[0]?.ToString() ?? "", lecteur[1]?.ToString() ?? "",
                           Convert.ToDouble(lecteur[2]), Convert.ToDouble(lecteur[3])));
            return liste;
        }

        public List<Vente> ListerCreditsEnCours()
        {
            var liste = new List<Vente>();
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = @"SELECT * FROM Ventes
                WHERE ModePaiement = 'Crédit' AND MontantPaye < MontantTotal
                ORDER BY DateVente ASC";
            using var lecteur = commande.ExecuteReader();
            while (lecteur.Read())
                liste.Add(LireVente(lecteur));
            return liste;
        }

        /// <summary>Ajoute un paiement partiel ou total à une vente à crédit.</summary>
        public void EnregistrerPaiement(int venteId, double montant)
        {
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = "UPDATE Ventes SET MontantPaye = MontantPaye + @montant WHERE Id=@id";
            commande.Parameters.AddWithValue("@montant", montant);
            commande.Parameters.AddWithValue("@id", venteId);
            commande.ExecuteNonQuery();
        }

        /// <summary>Note la date du jour comme dernière relance effectuée pour ce crédit.</summary>
        public void MarquerRelance(int venteId)
        {
            using var connexion = DatabaseHelper.ObtenirConnexion();
            using var commande = connexion.CreateCommand();
            commande.CommandText = "UPDATE Ventes SET DateDerniereRelance = @date WHERE Id=@id";
            commande.Parameters.AddWithValue("@date", DateTime.Now);
            commande.Parameters.AddWithValue("@id", venteId);
            commande.ExecuteNonQuery();
        }

        private static Vente LireVente(SqlDataReader lecteur) => new()
        {
            Id = lecteur.GetInt32(lecteur.GetOrdinal("Id")),
            Numero = lecteur["Numero"]?.ToString() ?? "",
            ClientId = lecteur["ClientId"] is DBNull ? null : lecteur.GetInt32(lecteur.GetOrdinal("ClientId")),
            ClientNom = lecteur["ClientNom"]?.ToString() ?? "",
            MontantTotal = lecteur.GetDouble(lecteur.GetOrdinal("MontantTotal")),
            MontantPaye = lecteur.GetDouble(lecteur.GetOrdinal("MontantPaye")),
            ModePaiement = lecteur["ModePaiement"]?.ToString() ?? "",
            VendeurNom = lecteur["VendeurNom"]?.ToString() ?? "",
            DateVente = lecteur.GetDateTime(lecteur.GetOrdinal("DateVente")),
            DateDerniereRelance = lecteur["DateDerniereRelance"] is DBNull
                ? null
                : lecteur.GetDateTime(lecteur.GetOrdinal("DateDerniereRelance"))
        };
    }
}

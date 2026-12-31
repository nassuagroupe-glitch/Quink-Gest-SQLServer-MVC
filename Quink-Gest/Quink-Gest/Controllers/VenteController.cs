using System;
using System.Collections.Generic;
using System.Linq;
using QuinkGest.Models;
using QuinkGest.Models.Repository;

namespace QuinkGest.Controllers
{
    /// <summary>
    /// Controller gérant le processus de vente : vérification du stock,
    /// enregistrement de la vente et décrémentation automatique du stock.
    /// </summary>
    public class VenteController
    {
        private readonly VenteRepository _venteRepository = new VenteRepository();

        private readonly List<LigneVente> _panier = new();

        public IReadOnlyList<LigneVente> Panier => _panier;

        public double Total => _panier.Count == 0 ? 0 : _panier.Sum(l => l.SousTotal());

        public (bool succes, string message) AjouterAuPanier(Produit produit, double quantite)
        {
            if (quantite <= 0)
                return (false, "La quantité doit être supérieure à zéro");

            // Les quantités déjà au panier comptent : le même produit peut être ajouté en plusieurs fois.
            var dejaAuPanier = Math.Round(_panier.Where(l => l.ProduitId == produit.Id).Sum(l => l.Quantite), 6);
            if (dejaAuPanier + quantite > produit.QuantiteStock + VenteRepository.ToleranceStock)
                return (false, $"Stock insuffisant pour {produit.Nom} (disponible : {produit.QuantiteStock} {produit.Unite}" +
                               (dejaAuPanier > 0 ? $", déjà {dejaAuPanier} dans le panier)" : ")"));

            _panier.Add(new LigneVente
            {
                ProduitId = produit.Id,
                NomProduit = produit.Nom,
                Unite = produit.Unite,
                Quantite = quantite,
                PrixUnitaire = produit.PrixVente
            });

            return (true, $"{produit.Nom} ajouté au panier");
        }

        public void ViderPanier() => _panier.Clear();

        public (bool succes, string message, int? venteId) ValiderVente(
            string clientNom, int? clientId, string modePaiement, string vendeurNom)
        {
            if (_panier.Count == 0)
                return (false, "Le panier est vide", null);

            // Un crédit doit toujours pouvoir être relancé : il faut un client du fichier Clients.
            if (modePaiement == "Crédit" && clientId == null)
                return (false, "Pour une vente à crédit, choisissez un client enregistré. " +
                               "S'il est nouveau, ajoutez-le d'abord dans Clients : le panier est conservé.", null);

            var vente = new Vente
            {
                ClientId = clientId,
                ClientNom = string.IsNullOrWhiteSpace(clientNom) ? "Client comptoir" : clientNom,
                ModePaiement = modePaiement,
                VendeurNom = vendeurNom,
                Lignes = new List<LigneVente>(_panier)
            };
            vente.MontantTotal = vente.CalculerTotal();
            vente.MontantPaye = modePaiement == "Crédit" ? 0 : vente.MontantTotal;

            try
            {
                var venteId = EnregistrerAvecNumeroLibre(vente);
                _panier.Clear();
                return (true, $"Vente {vente.Numero} enregistrée avec succès", venteId);
            }
            catch (StockInsuffisantException ex)
            {
                return (false, ex.Message, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de l'enregistrement : {ex.Message}", null);
            }
        }

        /// <summary>
        /// Numéro à la seconde ; si une autre vente l'a déjà pris (deux appareils), on ajoute -2, -3…
        /// </summary>
        private int EnregistrerAvecNumeroLibre(Vente vente)
        {
            var numero = "QG-" + DateTime.Now.ToString("yyyyMMddHHmmss");
            for (var essai = 1; ; essai++)
            {
                vente.Numero = essai == 1 ? numero : $"{numero}-{essai}";
                try
                {
                    return _venteRepository.Enregistrer(vente);
                }
                catch (NumeroDejaPrisException) when (essai < 100)
                {
                }
            }
        }

        public List<Vente> HistoriqueDuJour()
        {
            var debut = DateTime.Today;
            var fin = debut.AddDays(1).AddSeconds(-1);
            return _venteRepository.ListerParPeriode(debut, fin);
        }

        public double TotalVenduAujourdhui() => _venteRepository.TotalVenduAujourdhui();

        public List<Vente> HistoriquePeriode(DateTime debut, DateTime fin) => _venteRepository.ListerParPeriode(debut, fin);

        public List<Vente> CreditsEnCours() => _venteRepository.ListerCreditsEnCours();

        public (bool succes, string message) MarquerRelance(int venteId)
        {
            try
            {
                _venteRepository.MarquerRelance(venteId);
                return (true, "Relance enregistrée");
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de l'enregistrement de la relance : {ex.Message}");
            }
        }

        public (bool succes, string message) EnregistrerPaiementCredit(int venteId, double montant, double soldeActuel)
        {
            if (montant <= 0)
                return (false, "Le montant du paiement doit être supérieur à zéro");

            if (montant > soldeActuel + 0.01)
                return (false, $"Le montant dépasse le solde restant ({soldeActuel:N0} F)");

            try
            {
                _venteRepository.EnregistrerPaiement(venteId, montant);
                return (true, "Paiement enregistré");
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de l'enregistrement du paiement : {ex.Message}");
            }
        }
    }
}

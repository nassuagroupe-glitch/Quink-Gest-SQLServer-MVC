using System;
using System.Collections.Generic;
using System.Linq;
using QuinkGest.Models;
using QuinkGest.Models.Repository;

namespace QuinkGest.Controllers
{
    /// <summary>Point de vente d'un jour (graphique d'évolution).</summary>
    public record PointJour(DateTime Jour, double Total, int Nombre);

    /// <summary>Valeur nommée (barres horizontales : modes de paiement, produits, ancienneté…).</summary>
    public record ValeurNommee(string Nom, double Valeur, string Detail = "");

    /// <summary>Instantané des indicateurs affichés sur le tableau de bord.</summary>
    public class TableauDeBord
    {
        public double VentesJour { get; init; }
        public int NombreVentesJour { get; init; }
        public double VentesHier { get; init; }
        public double VentesMois { get; init; }
        public int NombreVentesMois { get; init; }
        public double CreditsEnCours { get; init; }
        public int NombreCredits { get; init; }
        public double ValeurStock { get; init; }
        public int NombreProduits { get; init; }
        public int NombreAlertes { get; init; }
        public int NombreRuptures { get; init; }
        public double DepensesMois { get; init; }

        public List<PointJour> Ventes14Jours { get; init; } = new();
        public List<ValeurNommee> ModesPaiement30Jours { get; init; } = new();
        public List<ValeurNommee> MeilleuresVentes30Jours { get; init; } = new();
        public List<ValeurNommee> CreditsParAnciennete { get; init; } = new();
        public List<Produit> StockASurveiller { get; init; } = new();
        public List<Vente> DernieresVentes { get; init; } = new();
    }

    /// <summary>
    /// Controller du tableau de bord : agrège ventes, crédits, stock et dépenses
    /// à partir des repositories (aucun accès SQL dans la vue).
    /// </summary>
    public class TableauDeBordController
    {
        private readonly VenteRepository _venteRepository = new VenteRepository();
        private readonly ProduitRepository _produitRepository = new ProduitRepository();
        private readonly DepenseRepository _depenseRepository = new DepenseRepository();

        public TableauDeBord Charger()
        {
            var aujourdhui = DateTime.Today;
            var demain = aujourdhui.AddDays(1);
            var debutMois = new DateTime(aujourdhui.Year, aujourdhui.Month, 1);
            var debut14 = aujourdhui.AddDays(-13);
            var debut30 = aujourdhui.AddDays(-29);

            // Évolution sur 14 jours (jours sans vente inclus à zéro)
            var parJour = _venteRepository.TotauxParJour(debut14, demain)
                .ToDictionary(p => p.jour.Date, p => p);
            var ventes14 = Enumerable.Range(0, 14)
                .Select(i => debut14.AddDays(i))
                .Select(j => parJour.TryGetValue(j, out var p) ? new PointJour(j, p.total, p.nombre) : new PointJour(j, 0, 0))
                .ToList();

            var ventesMois = _venteRepository.ListerParPeriode(debutMois, demain.AddSeconds(-1));
            var ventes30 = _venteRepository.ListerParPeriode(debut30, demain.AddSeconds(-1));
            var credits = _venteRepository.ListerCreditsEnCours();
            var produits = _produitRepository.ListerTout();

            var jour = ventes14[^1];
            var hier = ventes14[^2];

            return new TableauDeBord
            {
                VentesJour = jour.Total,
                NombreVentesJour = jour.Nombre,
                VentesHier = hier.Total,
                VentesMois = ventesMois.Sum(v => v.MontantTotal),
                NombreVentesMois = ventesMois.Count,
                CreditsEnCours = credits.Sum(v => v.Solde),
                NombreCredits = credits.Count,
                ValeurStock = produits.Sum(p => Math.Max(0, p.QuantiteStock) * p.PrixAchat),
                NombreProduits = produits.Count,
                NombreAlertes = produits.Count(p => p.QuantiteStock <= p.SeuilAlerte),
                NombreRuptures = produits.Count(p => p.QuantiteStock <= 0),
                DepensesMois = _depenseRepository.TotalDuMoisEnCours(),

                Ventes14Jours = ventes14,

                ModesPaiement30Jours = ventes30
                    .GroupBy(v => string.IsNullOrWhiteSpace(v.ModePaiement) ? "Non précisé" : v.ModePaiement)
                    .Select(g => new ValeurNommee(g.Key, g.Sum(v => v.MontantTotal), $"{g.Count()} vente(s)"))
                    .OrderByDescending(v => v.Valeur)
                    .ToList(),

                MeilleuresVentes30Jours = _venteRepository.MeilleuresVentes(debut30, demain, 5)
                    .Select(m => new ValeurNommee(m.produit, m.montant, $"{m.quantite:#,0.##} {m.unite}"))
                    .ToList(),

                CreditsParAnciennete = new List<ValeurNommee>
                {
                    TrancheCredit(credits, "Moins de 8 jours", 0, 7),
                    TrancheCredit(credits, "8 à 30 jours", 8, 30),
                    TrancheCredit(credits, "Plus de 30 jours", 31, int.MaxValue)
                },

                // Les produits les plus proches (ou en dessous) de leur seuil d'alerte
                StockASurveiller = produits
                    .OrderBy(p => p.SeuilAlerte > 0 ? p.QuantiteStock / p.SeuilAlerte : p.QuantiteStock)
                    .ThenBy(p => p.Nom)
                    .Take(6)
                    .ToList(),

                DernieresVentes = ventes30.OrderByDescending(v => v.DateVente).Take(6).ToList()
            };
        }

        private static ValeurNommee TrancheCredit(List<Vente> credits, string nom, int joursMin, int joursMax)
        {
            var tranche = credits.Where(v => v.JoursDepuisVente >= joursMin && v.JoursDepuisVente <= joursMax).ToList();
            return new ValeurNommee(nom, tranche.Sum(v => v.Solde), $"{tranche.Count} vente(s)");
        }
    }
}

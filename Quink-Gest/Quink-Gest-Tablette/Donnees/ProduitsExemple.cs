using QuinkGest.Controllers;
using QuinkGest.Models;

namespace QuinkGest.Tablette.Donnees;

/// <summary>
/// Catalogue d'exemple de 50 articles de quincaillerie (prix en francs CFA), identique à celui
/// de GestQuincaille. Les articles déjà présents (même référence) sont ignorés.
/// </summary>
public static class ProduitsExemple
{
    public static (bool succes, string message) Charger()
    {
        var controleur = new ProduitController();
        var presentes = controleur.ChargerTousLesProduits().Select(p => p.Reference).ToHashSet();
        var ajoutes = 0;
        foreach (var produit in Liste().Where(p => !presentes.Contains(p.Reference)))
        {
            var (succes, message) = controleur.AjouterProduit(produit);
            if (!succes) return (false, $"{ajoutes} produits ajoutés, puis : {message}");
            ajoutes++;
        }
        return (true, ajoutes == 0 ? "Les produits d'exemple sont déjà présents." : $"{ajoutes} produits d'exemple ajoutés.");
    }

    private static Produit P(string reference, string nom, string categorie, string unite,
        double prixAchat, double prixVente, double stock, double seuil) => new()
    {
        Reference = reference, Nom = nom, Categorie = categorie, Unite = unite,
        PrixAchat = prixAchat, PrixVente = prixVente, QuantiteStock = stock, SeuilAlerte = seuil
    };

    private static List<Produit> Liste() => new()
    {
        P("OUT-001", "Marteau de coffreur 500 g", "Outillage", "piece", 2500, 3500, 24, 5),
        P("OUT-002", "Tournevis plat 6 mm", "Outillage", "piece", 600, 1000, 40, 10),
        P("OUT-003", "Tournevis cruciforme PH2", "Outillage", "piece", 600, 1000, 35, 10),
        P("OUT-004", "Jeu de clés plates 8 pièces", "Outillage", "piece", 6500, 9500, 8, 3),
        P("OUT-005", "Pince universelle 200 mm", "Outillage", "piece", 2200, 3500, 15, 5),
        P("OUT-006", "Mètre ruban 5 m", "Outillage", "piece", 1200, 2000, 30, 8),
        P("OUT-007", "Scie à métaux", "Outillage", "piece", 2800, 4500, 10, 3),
        P("OUT-008", "Niveau à bulle 60 cm", "Outillage", "piece", 3000, 5000, 6, 3),
        P("OUT-009", "Truelle de maçon", "Outillage", "piece", 1500, 2500, 20, 5),
        P("OUT-010", "Brouette 90 L", "Outillage", "piece", 28000, 38000, 2, 2),
        P("PLO-001", "Tuyau PVC pression 32 mm (barre 4 m)", "Plomberie", "piece", 3200, 4500, 45, 10),
        P("PLO-002", "Coude PVC 32 mm", "Plomberie", "piece", 150, 300, 200, 50),
        P("PLO-003", "Té PVC 32 mm", "Plomberie", "piece", 200, 400, 150, 40),
        P("PLO-004", "Robinet de puisage 1/2\"", "Plomberie", "piece", 2500, 4000, 18, 5),
        P("PLO-005", "Mitigeur lavabo", "Plomberie", "piece", 12000, 18000, 4, 2),
        P("PLO-006", "Colle PVC 250 ml", "Plomberie", "piece", 1800, 2800, 25, 6),
        P("PLO-007", "Ruban téflon", "Plomberie", "piece", 150, 300, 120, 30),
        P("PLO-008", "Flexible de raccordement 40 cm", "Plomberie", "piece", 1500, 2500, 3, 5),
        P("PLO-009", "Vanne d'arrêt 3/4\"", "Plomberie", "piece", 3500, 5500, 12, 4),
        P("ELE-001", "Câble électrique 2,5 mm²", "Électricité", "metre", 350, 500, 300, 50),
        P("ELE-002", "Câble électrique 1,5 mm²", "Électricité", "metre", 250, 350, 400, 80),
        P("ELE-003", "Interrupteur simple", "Électricité", "piece", 600, 1000, 60, 15),
        P("ELE-004", "Prise de courant 2P+T", "Électricité", "piece", 800, 1500, 55, 15),
        P("ELE-005", "Ampoule LED 12 W", "Électricité", "piece", 700, 1200, 80, 20),
        P("ELE-006", "Disjoncteur 16 A", "Électricité", "piece", 2500, 4000, 20, 5),
        P("ELE-007", "Rallonge multiprise 5 prises", "Électricité", "piece", 3500, 5500, 12, 4),
        P("ELE-008", "Gaine ICTA 20 mm", "Électricité", "metre", 100, 200, 250, 50),
        P("ELE-009", "Ruban isolant", "Électricité", "piece", 250, 500, 90, 20),
        P("ELE-010", "Tableau électrique 8 modules", "Électricité", "piece", 9000, 14000, 1, 2),
        P("VIS-001", "Vis à bois 4x40 (boîte de 100)", "Visserie", "sachet", 1200, 2000, 35, 8),
        P("VIS-002", "Pointes 70 mm", "Visserie", "kg", 900, 1400, 60, 10),
        P("VIS-003", "Pointes 100 mm", "Visserie", "kg", 900, 1400, 45, 10),
        P("VIS-004", "Chevilles nylon 8 mm (sachet de 50)", "Visserie", "sachet", 500, 1000, 70, 15),
        P("VIS-005", "Boulons M10 avec écrou", "Visserie", "piece", 150, 300, 300, 50),
        P("VIS-006", "Tiges filetées M8 (1 m)", "Visserie", "piece", 700, 1200, 25, 5),
        P("VIS-007", "Rondelles M10 (sachet de 50)", "Visserie", "sachet", 400, 800, 4, 5),
        P("PEI-001", "Peinture à eau blanche 20 L", "Peinture", "piece", 22000, 30000, 10, 3),
        P("PEI-002", "Peinture glycéro 4 L", "Peinture", "piece", 11000, 16000, 8, 3),
        P("PEI-003", "Bombe de peinture aérosol", "Peinture", "piece", 1500, 2500, 40, 10),
        P("PEI-004", "Pinceau plat 50 mm", "Peinture", "piece", 500, 900, 50, 10),
        P("PEI-005", "Rouleau à peinture 180 mm", "Peinture", "piece", 1500, 2500, 25, 6),
        P("PEI-006", "Diluant 1 L", "Peinture", "litre", 1200, 2000, 30, 8),
        P("PEI-007", "Enduit de lissage 5 kg", "Peinture", "piece", 3500, 5500, 2, 4),
        P("MAT-001", "Ciment 50 kg", "Matériaux", "piece", 4200, 5000, 120, 20),
        P("MAT-002", "Fer à béton 8 mm (barre 12 m)", "Matériaux", "piece", 2300, 2800, 150, 30),
        P("MAT-003", "Fer à béton 10 mm (barre 12 m)", "Matériaux", "piece", 3500, 4200, 100, 25),
        P("MAT-004", "Fil d'attache recuit", "Matériaux", "kg", 900, 1400, 40, 10),
        P("MAT-005", "Tôle ondulée 2 m", "Matériaux", "piece", 4500, 6000, 60, 15),
        P("QUI-001", "Cadenas laiton 40 mm", "Serrurerie", "piece", 2000, 3500, 22, 5),
        P("QUI-002", "Serrure de porte complète", "Serrurerie", "piece", 7500, 11000, 7, 3)
    };
}

# QuinkGest Android 1.5.0 : essai de 35 jours et licence par magasin

Date : 31/12/2026. Conception validée dans son principe ; « une licence par magasin » demandé par le propriétaire.

## 1. Objectif et périmètre

- Toute nouvelle installation Android démarre en essai complet de 35 jours, sans Internet ni serveur.
- Le vendeur (Nassua Group) active ensuite le magasin par un code signé, créé sur son PC.
- Concerné : l'application Android (téléphone et tablette, base locale ou reliée au PC), et un nouveau générateur Windows réservé au vendeur.
- Non concerné : l'application PC Windows reste sans licence. Elle pourra faire l'objet d'un second lot.

| Formule | Prix | Dernier jour couvert |
|---|---|---|
| 1 an | 25 000 F CFA | début + 1 an − 1 jour |
| 3 ans | 50 000 F CFA | début + 3 ans − 1 jour |
| À vie | 100 000 F CFA | aucun |

Contact affiché : `Nassua Group : +225 01 01 10 37 01 (appel ou WhatsApp)`.

## 2. Une licence par magasin

- Chaque appareil reçoit un numéro `QG-XXXX-XXXX` à la première ouverture (alphabet sans 0, O, 1, I, L).
- Le premier appareil activé donne son numéro au magasin. Le code contient ce numéro **et le nom du magasin**.
- Sur un autre appareil du même magasin, le gérant colle **le même code**. L'appli demande : « Ce code appartient au magasin « X ». Rattacher cet appareil à ce magasin ? ». Après accord, l'appareil prend le numéro et le nom du magasin.
- Le code porte une **date de fin fixe**, calculée par le générateur. Tous les appareils expirent donc le même jour, et ressaisir un code ne prolonge rien.
- Partager la licence ne partage pas les données : chaque appareil en base locale garde son propre stock et ses propres ventes.

**Limite acceptée.** Sans serveur, l'appli ne peut ni compter les appareils ni empêcher un magasin de donner son code à un autre. La dissuasion est le nom du magasin, signé dans le code, toujours affiché dans le menu et sur la page Licence, et non modifiable. Un vrai contrôle demanderait un serveur d'activation.

## 3. Numéro d'appareil

- Dérivé de `ANDROID_ID` (SHA-256 puis alphabet du numéro) : il survit à une désinstallation, et le code du magasin peut être ressaisi.
- Il peut changer après une réinitialisation d'usine ou si la clé de signature de l'APK change. Le code du magasin reste alors utilisable par rattachement (§2).
- Si `ANDROID_ID` est absent, le numéro est tiré au hasard et conservé.
- L'APK continue d'être signé avec la clé actuelle (`%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore`). Ce fichier doit être sauvegardé : sans lui, plus aucune mise à jour ne s'installe par-dessus l'ancienne.

## 4. Format du code

Charge utile : version (1 octet), numéro (8, ASCII), formule (1), date d'émission (2), date de fin (2, 0xFFFF = à vie), identifiant aléatoire (6), longueur du nom (1), nom du magasin en UTF-8 (1 à 60 octets).
Elle est suivie d'une signature ECDSA P-256 / SHA-256 de 64 octets, le tout en Base32 par groupes de 5. Espaces, tirets, retours à la ligne et casse sont ignorés à la saisie. Le code se copie et se colle ; il est trop long pour être dicté. Le client peut coller la réponse WhatsApp entière : le code en est extrait.

## 5. États et règles

| État | Condition | Effet |
|---|---|---|
| Essai | aucun code, jour ≤ fin d'essai | tout fonctionne |
| Activée | code avec fin, jour ≤ fin | tout fonctionne |
| À vie | code à vie | tout fonctionne |
| Expirée | jour > fin | lecture seule |

- Essai : le jour d'installation est le jour 1 ; fin = installation + 34 jours. Pour un appareil déjà équipé (le TECNO), il commence au premier lancement de la 1.5.0, sans perte de données.
- Alerte orange à 7 jours restants ou moins, rouge une fois expirée.
- **Date reculée :** l'appli retient la dernière date vue et utilise la plus grande des deux.
- **Date avancée par erreur :** un code jamais utilisé sur l'appareil remet la dernière date vue à la plus grande valeur entre la date d'émission du code et l'horloge. Le vendeur peut ainsi débloquer un client en réémettant un code sans changer sa date de fin.
- Pour un même magasin, un code dont la fin est antérieure à celle en cours est refusé ; un code à vie n'est jamais remplacé par un code limité. Changer de magasin reste possible, après confirmation.
- Messages de refus : « Code invalide. », « Ce code est déjà expiré. », « Ce code est déjà actif sur cet appareil. », « Une licence plus longue est déjà active. »

## 6. Lecture seule

- Le verrou est placé dans `Donnees/AccesSql.cs`, seul passage vers la base, locale ou serveur : si la licence est expirée, toute commande autre qu'un `SELECT` est refusée. Un oubli dans un écran ne peut donc pas le contourner.
- Message : `Licence expirée : activez QuinkGest pour enregistrer (Nassua Group, +225 01 01 10 37 01).`
- Restent possibles : se connecter, consulter tous les modules, ouvrir la page Licence, activer.
- La création du premier compte et du schéma local n'est jamais bloquée.
- « Nouvelle vente » affiche dès l'ouverture que la licence est expirée, pour ne pas laisser composer un panier inutile.

## 7. Écrans Android

- **Page Licence** (menu, visible par tous les rôles) : état, magasin, numéro avec bouton « Copier », tarifs, contact, champ du code avec « Coller » et « Activer ».
- **Bouton « Demander par WhatsApp » :** ouvre WhatsApp avec un message prêt contenant le numéro, le nom du commerce et la fin en cours. Sans WhatsApp, le message est copié.
- **Bandeau** en haut du tableau de bord : discret pendant l'essai, orange les 7 derniers jours. Une fois la licence expirée, il est rouge et affiché sur tous les modules. Le toucher ouvre la page Licence.
- **Menu :** nom du magasin licencié. En base locale, le nom du commerce prend ce nom et son champ devient non modifiable. En base reliée au PC, les paramètres du PC ne sont pas modifiés.

## 8. Stockage sur l'appareil

Une base SQLite séparée, `licence.db`, dans le dossier privé de l'appli : elle existe aussi quand l'appareil travaille sur la base du PC. Elle contient une ligne `Licence` (numéro, début d'essai, dernière date vue, code signé) et les identifiants des codes utilisés. Le magasin, la formule et la fin sont toujours relus dans le code signé, revérifié à chaque lancement.
Désinstaller l'appli l'efface : un essai peut alors redémarrer, mais les données du magasin en base locale sont perdues elles aussi.

## 9. Générateur Windows

- Application WPF séparée, « Générateur de licences QuinkGest », avec un raccourci sur le Bureau du vendeur. Elle n'est jamais remise aux clients.
- Saisie : coller le message WhatsApp du client (numéro et fin repris automatiquement) ou taper le numéro ; nom du magasin ; formule ; date de début.
- Début proposé : aujourd'hui, ou le lendemain de la fin en cours si elle est à venir. Aucun jour payé ou d'essai n'est perdu ; la date reste modifiable.
- Résultat : code avec « Copier » et message de réponse prêt pour WhatsApp.
- Historique : date, magasin, numéro, formule, prix, fin, code. Recherche, « Recopier le code » et « Réémettre » avec la même fin à 0 F.
- Clé privée créée au premier lancement dans `%APPDATA%\Générateur de licences QuinkGest\`, propre à QuinkGest. Le bouton « Sauvegarder la clé et l'historique… » les copie vers une clé USB. La clé n'est jamais dans le dépôt, dans l'appli ni affichée.
- Seule la clé publique est intégrée à l'APK.

## 10. Organisation du code

| Élément | Contenu |
|---|---|
| `Quink-Gest-Licence` (bibliothèque) | numéro, formules et tarifs, Base32, code signé, calcul de l'état |
| `Quink-Gest-Generateur` (WPF) | coffre de clés, historique, émission, fenêtre |
| `Quink-Gest-Tablette/Licence` | stockage, activation, clé publique, page et bandeau |
| `Quink-Gest-Tests` (xUnit) | tests des trois précédents |

Point de départ : le module de licence de Sport-Pro (AtlanticFC), adapté au nom du magasin et à la date de fin fixe. Aucun fichier du projet PC n'est modifié.

## 11. Vérifications

- **Tests automatiques :** formats et signatures (code altéré, autre clé), jours 1, 28, 29, 35 et 36 de l'essai, 29 février, renouvellement anticipé, code ressaisi, rattachement d'un second appareil, horloge reculée ou avancée, licence à vie.
- **Verrou :** licence expirée, chaque écriture de chaque contrôleur est refusée et chaque lecture fonctionne.
- **Émulateur :** installation neuve, essai, expiration simulée, activation, mise à jour 1.4.x vers 1.5.0 avec données conservées.
- **Appareils réels :** le TECNO, après accord du propriétaire ; la tablette reliée au PC lorsqu'elle sera branchée.

## 12. Livraison

- `Bureau\APK Android\QuinkGest-Android-1.5.0.apk` (versionCode 5), qui inclut la règle « client obligatoire pour un crédit » de la 1.4.1.
- Générateur installé sur le PC du vendeur, avec son raccourci.

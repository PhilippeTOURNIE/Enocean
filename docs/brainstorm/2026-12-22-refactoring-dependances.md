# Refactoring sans régression et mise à jour des dépendances

## Contexte
- `Enocean.Core` est un portage C# de la bibliothèque Python `kipe/enocean` ; 39 tests passent.
- .NET 8 n'est plus supporté depuis novembre 2026. Presque tous les paquets ont du retard et `System.Text.Json` 8.0.0 (transitif, console) a deux failles de gravité haute.
- Le contrôle d'architecture relève 23 écarts, dont 4 graves (H1 à H4 de `.factory/arch-check.md`), déduits du code et pas encore reproduits.
- `fx gate` échoue avant toute modification : mise en forme et 8 avertissements de nullabilité.

## Objectif
Rendre la bibliothèque fiable sur la durée, sur un socle supporté, sans casser ce qui fonctionne.

## Utilisateurs
Le propriétaire du dépôt, seul utilisateur, à travers la console et les tests. L'API publique peut donc changer.

## Première tranche (MVP)
1. Filet de tests sur les zones non couvertes, et `fx gate` au vert.
2. Passage à .NET 10 LTS et mise à jour des paquets (Microsoft en 10.x, les autres en dernière version stable).
3. Correction des 4 bugs graves, chacun avec un test qui échoue avant :
   - H1 : réception bloquée sur une trame au CRC invalide ;
   - H2 : `EEP.xml` introuvable selon le répertoire courant, échec masqué ;
   - H3 : découverte de profils active pour le premier paquet seulement ;
   - H4 : files et arrêt partagés entre threads sans protection.
4. Refactoring au service de la fiabilité, dans le code touché par ces corrections.

## Hors périmètre
- Nouvelle API, nouvelle interface, nouveaux profils EnOcean, essai sur matériel.
- Écarts moyens et mineurs sans lien avec les 4 bugs : ils restent listés pour une suite.

## Approche retenue
Filet de tests, puis petites étapes livrées en plusieurs PR courtes. Alternatives écartées :
- dépendances d'abord : la montée de version ne serait protégée que par les tests actuels ;
- une seule PR : trop lourde à relire, régression difficile à localiser.

## Mesure du succès
- Les 39 tests actuels et les nouveaux passent sous .NET 10 ; un test existant ne change que si l'API change.
- `fx gate` est vert ; aucun paquet vulnérable, y compris transitif.
- Chacun des 4 bugs graves est couvert par un test.

## Questions ouvertes
- Licence : le dépôt est public et sans fichier de licence, alors que le projet d'origine serait sous MIT. À vérifier.

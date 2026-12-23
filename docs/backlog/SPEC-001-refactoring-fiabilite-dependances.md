# SPEC-001 — Fiabiliser la bibliothèque sur un socle supporté, sans régression
Date: 2026-12-22 | Source: brief validé `docs/brainstorm/2026-12-22-refactoring-dependances.md` (aucun ticket existant)

## Problème
- La bibliothèque de communication EnOcean repose sur un socle technique qui n'est plus supporté depuis novembre 2026.
- Presque toutes ses dépendances sont en retard, et l'une d'elles présente deux failles de gravité haute.
- 23 écarts de conception sont relevés, dont 4 graves, déduits de l'analyse et pas encore reproduits :
  - H1 : la réception se bloque sur une trame à la somme de contrôle invalide ;
  - H2 : le catalogue des profils EnOcean peut être introuvable selon l'endroit de lancement, et l'échec est masqué ;
  - H3 : la découverte de profils ne fonctionne que pour le premier paquet ;
  - H4 : la réception et l'arrêt ne sont pas sûrs quand plusieurs traitements s'exécutent en même temps.
- Le contrôle qualité échoue avant toute modification (mise en forme et 8 avertissements), et des zones ne sont couvertes par aucun test.

## Utilisateur cible
Le propriétaire du dépôt, seul utilisateur à ce jour, à travers la console et les tests. L'interface publique de la bibliothèque peut donc changer.

## Valeur
L'utilisateur peut compter sur la bibliothèque dans la durée : la réception survit à une trame corrompue, les profils sont trouvés et découverts de façon fiable, l'arrêt est sûr, le socle reçoit à nouveau des correctifs de sécurité, et ce qui fonctionnait fonctionne toujours.

## Indicateur de succès
À l'issue de la tranche MVP, échéance le 2027-03-31 (proposé) :
- tests en réussite : 100 %, dont les 39 actuels (base : 39/39) et les nouveaux, sur le nouveau socle ; un test existant ne change que si l'interface publique change ;
- bugs graves couverts par un test qui échouait avant correction : 4/4 (base : 0/4) ;
- dépendances vulnérables, directes ou indirectes : 0 (base : au moins 1, avec 2 failles hautes) ;
- contrôle qualité : réussi, 0 avertissement (base : en échec, 8 avertissements de nullabilité).

## Découpage
- MVP :
  1. Filet de tests sur les zones non couvertes et contrôle qualité réussi.
  2. Passage à un socle supporté et mise à jour des dépendances.
  3. Correction des 4 bugs graves H1 à H4, chacun avec un test qui échoue avant correction.
  4. Refactoring au service de la fiabilité, limité au code touché par ces corrections.
- Plus tard : traitement des écarts moyens et mineurs sans lien avec les 4 bugs, qui restent listés.

## Hors-scope
- Nouvelle interface publique pour de nouveaux usages et nouvelle interface utilisateur.
- Nouveaux profils EnOcean.
- Essai sur matériel.
- Écarts moyens et mineurs sans lien avec les 4 bugs graves.

## Priorité
Valeur: H — Effort: M — Risque: M — Le socle n'est plus supporté et des failles hautes sont présentes ; les bugs ne sont pas encore reproduits et aucun essai sur matériel n'est prévu.

## Contraintes imposées par le demandeur
- Socle cible : .NET 10 LTS (actuel : .NET 8).
- Paquets Microsoft en 10.x, les autres en dernière version stable.
- Ordre : filet de tests, puis petites étapes livrées en plusieurs PR courtes (écartés : dépendances d'abord, PR unique).
- Absence de régression vérifiée par des tests automatisés seuls.

## Questions ouvertes
Q1: Le dépôt est public et sans fichier de licence, alors que le projet d'origine (`kipe/enocean`) serait sous MIT : quelle licence appliquer, après vérification ?
Q2: L'échéance du 2027-03-31, proposée faute d'échéance dans le brief, est-elle validée ?
Q3: Si l'un des bugs H1 à H4 n'est pas reproductible par un test, peut-il être écarté avec une justification écrite (proposé : oui, l'indicateur portant alors sur les bugs reproduits) ?

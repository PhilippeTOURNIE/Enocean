# SPEC-002 — Corriger les écarts moyens M1 à M8 restés après la fiabilisation
Date: 2026-12-22 | Source: demande du propriétaire, suite de SPEC-001 ; écarts moyens M1 à M8 de `.factory/arch-check.md`

## Problème
SPEC-001 laisse de côté, en tout ou partie, huit écarts moyens déduits de l'analyse et pas encore reproduits :
- M1 : la boucle d'envoi occupe un cœur en permanence quand la file est vide ;
- M2 : une erreur du traitement fourni par l'utilisateur (callback) ou de l'analyse n'est pas gérée pendant la réception (SPEC-001 ne corrige que la relecture de la trame après une erreur du callback) ;
- M3 : la lecture du Base ID bloque jusqu'à 10 s et n'aboutit jamais avec un callback ;
- M4 : les communicateurs partagent un même journal ;
- M5 : l'état interne est exposé et modifiable de l'extérieur ;
- M6 : les valeurs décodées changent de format selon les réglages régionaux du poste ;
- M7 : le port série n'est jamais libéré ;
- M8 : une différence de casse dans un nom empêche de construire la solution sous Linux.

## Utilisateur cible
Le propriétaire du dépôt, seul utilisateur à ce jour. L'interface publique de la bibliothèque peut changer.

## Valeur
L'utilisateur peut laisser la bibliothèque tourner sans occuper inutilement le poste, obtient le Base ID sans attente bloquante, reçoit sans interruption non maîtrisée, lit les mêmes valeurs sur tous les postes et peut construire la solution sous Linux.

## Indicateur de succès
Échéance : 2027-06-30 (proposé).
- Tranche MVP : 3/3 écarts (M1, M3, M8) corrigés, chacun prouvé par un contrôle automatisé en échec avant correction (base : 0/3) :
  - occupation d'un cœur avec une file vide : moins de 5 % (proposé ; base estimée : un cœur entier, non mesurée) ;
  - Base ID obtenu en 1 s au plus après la réponse du module, avec et sans callback (proposé ; base : jusqu'à 10 s, et jamais avec un callback) ;
  - construction réussie sous Linux (base : impossible, déduit de l'analyse).
- Ensemble : 8/8 écarts fermés (base : 0/8), hors ceux que SPEC-001 aura déjà corrigés et qui sont retirés du compte.
- Aucune régression : 100 % des tests automatisés en réussite (base : ceux livrés par SPEC-001).

## Découpage
- MVP : M1, M3 et M8, les écarts cités en premier par le demandeur.
- Plus tard : M2, M4, M5, M6 et M7, dans le périmètre de cet item, après le MVP.

## Hors-scope
- Les bugs graves H1 à H4 et la mise à niveau du socle, traités par SPEC-001.
- Les écarts moyens M9 et M10 et les écarts mineurs I1 à I9.
- Tout écart, ou partie d'écart, déjà corrigé par SPEC-001 au moment de la spec : à retirer.
- Nouveaux usages, nouvelle interface utilisateur, nouveaux profils EnOcean.
- Essai sur matériel.

## Priorité
Valeur: M — Effort: M — Risque: M — Gêne réelle mais sans écart grave ; plusieurs points touchent la réception et l'interface publique, sans essai sur matériel et sans reproduction préalable.

## Contraintes imposées par le demandeur
- À traiter après la livraison de SPEC-001.
- Aucune régression.
- Vérification par tests automatisés seuls.
- Socle : .NET 10 LTS.
- L'interface publique est modifiable.

## Questions ouvertes
Q1: L'échéance du 2027-06-30, proposée faute d'échéance dans la demande, est-elle validée ?
Q2: Les seuils proposés (moins de 5 % d'un cœur à vide ; Base ID en 1 s au plus après la réponse) sont-ils validés ?
Q3: Le découpage est-il validé (M1, M3, M8 d'abord, puis M2 et M4 à M7), ou les huit écarts doivent-ils être livrés ensemble ?
Q4: La construction sous Linux peut-elle être prouvée par un contrôle automatisé exécuté sous Linux, ou un contrôle de la casse des noms suffit-il (proposé : exécution sous Linux si disponible) ?
Q5: Pour M6, quel format attendu : séparateur décimal fixe (point) quel que soit le poste (proposé), ou valeur numérique sans format ?
Q6: Si un écart n'est pas reproductible par un contrôle automatisé, peut-il être écarté avec une justification écrite (proposé : oui) ?

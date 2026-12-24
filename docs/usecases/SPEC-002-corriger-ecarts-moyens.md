# SPEC-002 — Cas d'utilisation — Corriger les écarts moyens : boucle au repos, Base ID et construction sous Linux
Source: docs/specs/SPEC-002-corriger-ecarts-moyens.md | Domaine: communication-radio

## Périmètre
```mermaid
flowchart LR
  A1["Propriétaire"]
  subgraph SYS["Bibliothèque EnOcean"]
    UC8(["Laisser tourner la communication sans occuper le poste"])
    UC9(["Obtenir le Base ID"])
    UC10(["Répondre à un apprentissage UTE avec un callback"])
    UC11(["Construire la solution sous Linux"])
  end
  S1[["Module EnOcean sur port série"]]
  S2[["Construction automatisée sous Linux"]]
  A1 --- UC8
  A1 --- UC9
  A1 --- UC10
  A1 --- UC11
  UC8 --- S1
  UC9 --- S1
  S1 --- UC10
  UC11 --- S2
```
- Dans le système : M1, boucle de traitement au repos.
- Dans le système : M3, demande du Base ID.
- Dans le système : M8, construction de la solution sous Linux.
- Dans le système : activation explicite de l'apprentissage UTE avec un callback.
- Hors système : M2, M4 à M7 (tranche suivante), M9, M10, I1 à I9.
- Hors système : H1 à H4 et mise à niveau du socle (SPEC-001) ; écarts déjà corrigés par SPEC-001.
- Hors système : nouveaux usages, nouvelle interface utilisateur, nouveaux profils EnOcean, essai sur matériel.
- Hors système : module EnOcean et construction automatisée (acteurs externes).

## Acteurs
| Acteur | Type | Rôle ou policy | Cas d'utilisation |
|---|---|---|---|
| Propriétaire | principal, humain | aucun (Authorization : none) ; seul utilisateur | UC8, UC9, UC10, UC11 |
| Module EnOcean | principal (UC10) et secondaire, système | aucun | UC8, UC9, UC10 |
| Construction automatisée sous Linux | secondaire, système | aucun | UC11 |

## Catalogue
| UC | Nom | Acteur principal | Règles | ACs | Couche |
|---|---|---|---|---|---|
| UC8 | Laisser tourner la communication sans occuper le poste | Propriétaire | R1 | AC13, AC14 | API |
| UC9 | Obtenir le Base ID | Propriétaire | R2, R3, R4 | AC16, AC18, AC19, AC20, AC21, AC22, AC23 | API |
| UC10 | Répondre à un apprentissage UTE avec un callback | Module EnOcean | R5 | AC25, AC26 | API |
| UC11 | Construire la solution sous Linux | Propriétaire | NFR1 | AC24 | E2E |

## Fiches
### UC8 — Laisser tourner la communication sans occuper le poste
- Objectif : garder la communication active sans occuper le processeur | Déclencheur : démarrage de la boucle de traitement | Préconditions : communicateur créé, liaison disponible.
- Garanties : succès, repos économe et paquet déposé envoyé sans délai perceptible / minimales, arrêt et erreur d'envoi inchangés (SPEC-001 UC6, UC4-E2).
- Scénario nominal UC8-nominal (AC13, AC14) :
  1. Le propriétaire démarre la boucle de traitement, file d'envoi vide.
  2. Le système attend sans occuper le processeur : moins de 250 ms de temps processeur sur 5 s.
  3. Le propriétaire dépose un paquet après au moins 1 s de repos.
  4. Le système écrit sa trame sur la liaison en moins de 100 ms.

### UC9 — Obtenir le Base ID
- Objectif : connaître l'adresse de base du module | Déclencheur : demande du propriétaire | Préconditions : communicateur créé ; en nominal, callback fourni, boucle active, Base ID inconnu.
- Garanties : succès, les 4 octets du Base ID rendus / minimales, appelant non bloqué, aucune erreur levée, chaque paquet traité exactement une fois et dans l'ordre.
- Scénario nominal UC9-nominal (AC16, AC18) :
  1. Le propriétaire demande le Base ID.
  2. Le système rend la main en moins de 100 ms, la demande restant en cours, et interroge le module.
  3. Le module répond `FF:87:CA:00`.
  4. Le système remet la réponse une fois au callback et rend le Base ID au plus 1 s après la réponse.
- UC9-A1 (à l'étape 1, AC22) : Base ID déjà connu ; le système le rend en moins de 100 ms, sans nouvelle demande au module.
- UC9-A2 (à l'étape 1, AC23) : sans callback, la file de réception contient les trames A et B, le module envoie C puis la réponse ; la file rend A, B, C, réponse, chacun une fois, et la demande aboutit.
- UC9-A3 (à l'étape 1, AC21) : une demande précédente s'est terminée sans Base ID et sa réponse est arrivée ensuite ; le système l'ignore, envoie une seconde demande et rend `FF:87:CA:00`.
- UC9-A4 (à l'étape 1, —) : deux demandes simultanées obtiennent la même valeur.
- UC9-A5 (à l'étape 1, —) : demande faite depuis le callback ; elle rend la main, l'attente du résultat dans le callback n'étant pas garantie.
- UC9-E1 (à l'étape 3, AC19) : module silencieux ; la demande se termine sans Base ID entre 10 s et 10,5 s, sans exception.
- UC9-E2 (à l'étape 3, AC19) : le module n'envoie qu'une réponse non valide (en erreur) ; même issue que UC9-E1.
- UC9-E3 (à l'étape 3, AC20) : arrêt demandé, demande en cours depuis 200 ms ; elle se termine sans Base ID en moins de 200 ms.
- UC9-E4 (à l'étape 2, —) : aucune boucle de traitement active ; la demande reste en file d'envoi et se termine sans Base ID.
- UC9-A6 (à l'étape 3, —) : Base ID fixé à la main pendant la demande ; elle se termine avec cette valeur, que la réponse du module ne remplace pas.
- UC9-E5 (à l'étape 3, —) : la réponse est la première trame lue après une resynchronisation ; elle est remise sans terminer la demande, qui peut se terminer sans Base ID à 10 s ; le propriétaire la renouvelle.

```mermaid
flowchart TD
  D["Demande du Base ID"] --> K{"Base ID connu"}
  K -->|"oui"| A1["UC9-A1 rendu sans demande"]
  K -->|"non"| B{"Boucle active"}
  B -->|"non"| E4["UC9-E4 sans Base ID"]
  B -->|"oui"| Q["Demande au module, appelant libéré"]
  Q --> I{"Issue sous 10 s"}
  I -->|"réponse valide"| N["UC9-nominal Base ID rendu"]
  I -->|"silence"| E1["UC9-E1 sans Base ID"]
  I -->|"réponse non valide"| E2["UC9-E2 sans Base ID"]
  I -->|"arrêt demandé"| E3["UC9-E3 sans Base ID"]
```

### UC10 — Répondre à un apprentissage UTE avec un callback
- Objectif : n'associer un équipement que par choix du propriétaire | Déclencheur : demande d'apprentissage UTE reçue | Préconditions : callback fourni, Base ID `FF:87:CA:00` connu.
- Garanties : succès, une réponse mise en file d'envoi / minimales, demande remise au callback, aucune réponse sans activation explicite. Sans callback : SPEC-001 UC5, inchangé.
- Scénario nominal UC10-nominal (AC26) :
  1. Le propriétaire active explicitement l'apprentissage, à la création ou ensuite.
  2. Le système retient cette activation.
  3. Le module transmet la demande d'apprentissage UTE de `05:91:62:C6`.
  4. Le système met en file d'envoi 1 réponse d'émetteur `FF:87:CA:00` vers `05:91:62:C6`.
- UC10-E1 (à l'étape 1, AC25) : apprentissage non activé explicitement, la valeur par défaut ne comptant pas ; le système remet la demande une fois au callback, sans réponse.
- UC10-E2 (à l'étape 4, —) : Base ID inconnu ; aucune réponse.

### UC11 — Construire la solution sous Linux
- Objectif : obtenir une solution qui se construit sous Linux | Déclencheur : lancement de la construction automatisée | Préconditions : clone neuf du dépôt, Linux, SDK .NET 10.
- Garanties : succès, 0 erreur / minimales, construction sous Windows inchangée.
- Scénario nominal UC11-nominal (AC24) :
  1. Le propriétaire fait lancer la construction automatisée sur un clone neuf.
  2. La construction automatisée restaure puis construit `enocean.api.sln`.
  3. Le système se construit avec 0 erreur.

## Matrice de couverture
| Scénario | ACs | Couche | Test attendu |
|---|---|---|---|
| UC8-nominal | AC13 | API | UC8-nominal : au repos, moins de 250 ms de temps processeur en 5 s |
| UC8-nominal | AC14 | API | UC8-nominal : un paquet déposé au repos est écrit en moins de 100 ms |
| UC9-nominal | AC16 | API | UC9-nominal : avec callback, le Base ID est rendu après la réponse |
| UC9-nominal | AC18 | API | UC9-nominal : l'appelant reprend la main en moins de 100 ms |
| UC9-A1 | AC22 | API | UC9-A1 : un Base ID connu est rendu sans nouvelle demande |
| UC9-A2 | AC23 | API | UC9-A2 : sans callback, la file rend A, B, C puis la réponse |
| UC9-A3 | AC21 | API | UC9-A3 : la réponse tardive est ignorée et une 2e demande est envoyée |
| UC9-A4 | — | API | UC9-A4 : deux demandes simultanées obtiennent la même valeur |
| UC9-A5 | — | API | UC9-A5 : une demande depuis le callback rend la main |
| UC9-E1 | AC19 | API | UC9-E1 : module silencieux, aucun Base ID après 10 s |
| UC9-E2 | AC19 | API | UC9-E2 : réponse en erreur, aucun Base ID après 10 s |
| UC9-E3 | AC20 | API | UC9-E3 : l'arrêt termine la demande sans Base ID |
| UC9-E4 | — | API | UC9-E4 : sans boucle active, la demande se termine sans Base ID |
| UC9-A6 | — | API | UC9-A6 : la valeur fixée à la main termine la demande et reste |
| UC9-E5 | — | API | UC9-E5 : la première réponse après resynchronisation ne termine pas la demande |
| UC10-nominal | AC26 | API | UC10-nominal : apprentissage activé, une réponse UTE est mise en file |
| UC10-E1 | AC25 | API | UC10-E1 : apprentissage non activé, aucune réponse UTE |
| UC10-E2 | — | API | UC10-E2 : Base ID inconnu, aucune réponse UTE |
| UC11-nominal | AC24 | E2E | UC11-nominal : la solution se construit sous Linux avec 0 erreur |

- AC15 (withdrawn) : couvert par AC5 de SPEC-001 (UC4-A1). AC17 (withdrawn) : couvert par AC10 de SPEC-001 (UC5-nominal) et AC23.
- Sans callback (R5) : déjà prouvé par SPEC-001 UC5-nominal, sans test en double.
- Bornes de temps des AC13, AC16, AC18, AC19, AC20 et AC22 : bornes de test non validées par le demandeur (A15).

## Écarts
- AC manquant: UC9-A2 — AC23 vérifie l'ordre de la file, pas le Base ID rendu sans callback (R2).
- AC manquant: UC9-A4 — deux demandes simultanées obtiennent la même valeur (API contract).
- AC manquant: UC9-A5 — demande faite depuis le callback (A4).
- AC manquant: UC9-E2 — réponse de succès sans 4 octets (R3) ; AC19 ne vérifie que la réponse en erreur.
- AC manquant: UC9-E4 — demande sans boucle de traitement active (A5).
- AC manquant: UC10-E2 — avec callback et Base ID inconnu, aucune réponse (Unchanged).
- Acteur Propriétaire sans ligne d'autorisation : déduit de Problem et de « seul utilisateur » (API contract).
- UC11 traduit NFR1 (vérification de la solution, pas un comportement de la bibliothèque) ; NFR2 et NFR3 sans AC.

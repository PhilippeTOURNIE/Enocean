# SPEC-001 — Cas d'utilisation — Fiabiliser la bibliothèque sur un socle supporté, sans régression
Source: docs/specs/SPEC-001-refactoring-fiabilite-dependances.md | Domaine: communication-radio, profils-equipements

## Périmètre
```mermaid
flowchart LR
  A1["Propriétaire"]
  subgraph SYS["Bibliothèque EnOcean"]
    UC1(["Recevoir les paquets radio"])
    UC2(["Décoder un message avec un profil"])
    UC3(["Découvrir les profils d'un équipement"])
    UC4(["Construire et envoyer un paquet"])
    UC5(["Répondre à un apprentissage UTE"])
    UC6(["Arrêter la communication"])
    UC7(["Vérifier le socle de la solution livrée"])
  end
  S1[["Module EnOcean sur port série"]]
  A1 --- UC1
  A1 --- UC2
  A1 --- UC3
  A1 --- UC4
  A1 --- UC6
  A1 --- UC7
  S1 --- UC5
  UC1 --- S1
  UC4 --- S1
  UC5 -.->|"«extend»"| UC1
```
- Dans le système : filet de tests sur les zones non couvertes, contrôle qualité réussi.
- Dans le système : passage à .NET 10 LTS et mise à jour des dépendances.
- Dans le système : correction de H1 à H4, chacun avec un test qui échoue avant correction, ou écarté avec justification écrite.
- Dans le système : refactoring limité au code touché par ces corrections.
- Hors système : nouvelle interface publique pour de nouveaux usages, nouvelle interface utilisateur.
- Hors système : nouveaux profils EnOcean, essai sur matériel.
- Hors système : écarts moyens et mineurs sans lien avec les 4 bugs graves ; licence (tâche séparée).
- Hors système : module EnOcean sur port série (acteur externe).

## Acteurs
| Acteur | Type | Rôle ou policy | Cas d'utilisation |
|---|---|---|---|
| Propriétaire | principal, humain | aucun (Authorization : none) ; seul utilisateur | UC1, UC2, UC3, UC4, UC6, UC7 |
| Module EnOcean | principal (UC5) et secondaire, système | aucun | UC1, UC4, UC5 |

## Catalogue
| UC | Nom | Acteur principal | Règles | ACs | Couche |
|---|---|---|---|---|---|
| UC1 | Recevoir les paquets radio | Propriétaire | R1, R4 | AC1, AC6 | API |
| UC2 | Décoder un message avec un profil | Propriétaire | R2, R6 | AC2, AC3, AC8 | API |
| UC3 | Découvrir les profils d'un équipement | Propriétaire | R2, R3 | AC4 | API |
| UC4 | Construire et envoyer un paquet | Propriétaire | R2, R4, R6 | AC5, AC9 | API |
| UC5 | Répondre à un apprentissage UTE | Module EnOcean | R6 | AC10 | API |
| UC6 | Arrêter la communication | Propriétaire | R5 | AC7 | API |
| UC7 | Vérifier le socle de la solution livrée | Propriétaire | NFR1, NFR2 | AC11, AC12 | E2E |

## Fiches
### UC1 — Recevoir les paquets radio
- Objectif : obtenir chaque paquet reçu | Déclencheur : le module transmet des trames | Préconditions : communication ouverte.
- Garanties : succès, chaque paquet valide remis exactement une fois, dans l'ordre / minimales, aucune trame invalide remise.
- UC1-nominal (AC1) : 1. Le propriétaire met le communicateur en réception avec un callback. 2. Le système analyse les trames reçues. 3. Le propriétaire reçoit chaque paquet dans son callback.
- UC1-A1 (à l'étape 2, AC1) : somme de contrôle d'en-tête ou de données invalide ; le système rejette la trame et traite la suivante.
- UC1-A2 (à l'étape 3, AC6) : sans callback, le propriétaire lit les paquets dans la file de réception depuis un autre fil.
- UC1-E1 (à l'étape 2, —) : erreur de port ; le communicateur s'arrête.

```mermaid
flowchart TD
  D["Trame reçue"] --> P{"Port en erreur"}
  P -->|"oui"| E1["UC1-E1 arrêt du communicateur"]
  P -->|"non"| C{"Somme de contrôle valide"}
  C -->|"non"| R["UC1-A1 trame rejetée"]
  R --> D
  C -->|"oui"| K{"Callback fourni"}
  K -->|"oui"| N["UC1-nominal remise au callback"]
  K -->|"non"| F["UC1-A2 remise à la file de réception"]
```

### UC2 — Décoder un message avec un profil
- Objectif : lire les valeurs d'un message | Déclencheur : demande de décodage | Préconditions : trame disponible.
- Garanties : succès, valeurs identiques à la référence Python / minimales, jamais de résultat vide qui masque un catalogue illisible.
- UC2-nominal (AC8) : 1. Le propriétaire demande le décodage d'une trame avec le profil A5-02-05. 2. Le système consulte le catalogue `EEP.xml` livré. 3. Le système rend les valeurs, dont `TMP`.
- UC2-A1 (à l'étape 2, AC2) : processus lancé depuis un répertoire vide ; le système utilise le catalogue livré et le résultat contient `TMP`.
- UC2-A2 (à l'étape 2, —) : deux chargements simultanés du catalogue ; les deux aboutissent en lecture seule.
- UC2-E1 (à l'étape 2, AC3) : catalogue tronqué ; erreur qui nomme `EEP.xml`, sans résultat de décodage.
- UC2-E2 (à l'étape 2, —) : profil inconnu ; aucun résultat.

### UC3 — Découvrir les profils d'un équipement
- Objectif : identifier un équipement | Déclencheur : demande de découverte sur un paquet | Préconditions : paquet créé.
- Garanties : succès, même résultat quel que soit le rang de création du paquet / minimales, format des résultats inchangé.
- UC3-nominal (AC4) : 1. Le propriétaire demande la découverte RPS, func 0x01, type 0x01, sur un paquet, même créé après un premier. 2. Le système consulte le catalogue. 3. Le système rend `Switch Buttons  Push Button`.
- UC3-E1 (à l'étape 2, —) : profil inconnu ; aucun résultat.
- UC3-E2 (à l'étape 2, —) : catalogue illisible ; erreur explicite, jamais un résultat vide.

### UC4 — Construire et envoyer un paquet
- Objectif : émettre un paquet vers un équipement | Déclencheur : demande du propriétaire | Préconditions : communication ouverte.
- Garanties : succès, chaque paquet envoyé exactement une fois, dans l'ordre de dépôt / minimales, une erreur d'envoi arrête le communicateur.
- UC4-nominal (AC9) : 1. Le propriétaire demande la trame A5-02-05 avec `TMP` = 26,6667 et l'émetteur `01:81:B7:44`. 2. Le système construit les octets attendus. 3. Le propriétaire dépose le paquet à envoyer. 4. Le système l'écrit sur le port série.
- UC4-A1 (à l'étape 3, AC5) : 4 fils déposent chacun 2 500 paquets pendant les retraits ; 10 000 paquets sont retirés une fois chacun, dans l'ordre de dépôt de leur fil.
- UC4-E1 (à l'étape 2, —) : catalogue illisible ; erreur explicite, aucune trame construite.
- UC4-E2 (à l'étape 4, —) : erreur d'envoi ou de port ; le communicateur s'arrête.

### UC5 — Répondre à un apprentissage UTE
- Objectif : répondre à une demande d'apprentissage | Déclencheur : demande UTE reçue (extension d'UC1) | Préconditions : Base ID `FF:87:CA:00` lu dans la réponse du module, sans callback.
- Garanties : succès, une seule réponse mise en file d'envoi / minimales, comportement identique à la référence Python.
- UC5-nominal (AC10) : 1. Le module transmet la demande d'apprentissage UTE. 2. Le système met en file d'envoi 1 réponse d'émetteur `FF:87:CA:00` vers `05:91:62:C6`. 3. Le module reçoit la réponse écrite sur le port série.

### UC6 — Arrêter la communication
- Objectif : arrêter la bibliothèque de façon sûre | Déclencheur : demande d'arrêt | Préconditions : communicateur créé.
- Garanties : succès, la boucle de traitement prend fin / minimales, les paquets non encore envoyés ne sont pas envoyés.
- UC6-nominal (AC7) : 1. Le propriétaire demande l'arrêt depuis un autre fil. 2. Le système termine la boucle de traitement en moins de 1 s. 3. Le propriétaire constate la fin de la boucle.
- UC6-A1 (à l'étape 1, —) : arrêt demandé avant l'exécution de la boucle ; celle-ci prend fin.
- UC6-A2 (à l'étape 1, —) : second arrêt ; sans effet.

### UC7 — Vérifier le socle de la solution livrée
- Objectif : s'assurer d'un socle supporté et sans vulnérabilité | Déclencheur : livraison | Préconditions : solution livrée.
- Garanties : succès, socle .NET 10 LTS et 0 paquet vulnérable / minimales, tout écart est visible.
- UC7-nominal (AC11, AC12) : 1. Le propriétaire lit le framework cible des 3 projets. 2. Le système présente `net10.0` pour les 3. 3. Le propriétaire restaure la solution et liste les paquets vulnérables, transitifs inclus. 4. Le système liste 0 paquet.

## Matrice de couverture
| Scénario | ACs | Couche | Test attendu |
|---|---|---|---|
| UC1-nominal | AC1 | API | UC1-nominal : la trame intacte est remise une fois au callback |
| UC1-A1 | AC1 | API | UC1-A1 : la trame altérée est rejetée et la suivante est reçue |
| UC1-A2 | AC6 | API | UC1-A2 : 1 000 paquets lus une fois chacun dans la file |
| UC1-E1 | — | API | UC1-E1 : une erreur de port arrête le communicateur |
| UC2-nominal | AC8 | API | UC2-nominal : TMP vaut 26,7 °C avec le profil A5-02-05 |
| UC2-A1 | AC2 | API | UC2-A1 : TMP décodé depuis un répertoire vide |
| UC2-A2 | — | API | UC2-A2 : deux chargements simultanés du catalogue aboutissent |
| UC2-E1 | AC3 | API | UC2-E1 : catalogue tronqué, erreur nommant EEP.xml |
| UC2-E2 | — | API | UC2-E2 : aucun résultat pour un profil inconnu |
| UC3-nominal | AC4 | API | UC3-nominal : le second paquet découvre Switch Buttons Push Button |
| UC3-E1 | — | API | UC3-E1 : découverte sans résultat pour un profil inconnu |
| UC3-E2 | — | API | UC3-E2 : découverte sur catalogue illisible, erreur explicite |
| UC4-nominal | AC9 | API | UC4-nominal : la trame construite a les octets attendus |
| UC4-A1 | AC5 | API | UC4-A1 : 10 000 paquets concurrents retirés une fois, en ordre |
| UC4-E1 | — | API | UC4-E1 : construction sur catalogue illisible, erreur explicite |
| UC4-E2 | — | API | UC4-E2 : une erreur d'envoi arrête le communicateur |
| UC5-nominal | AC10 | API | UC5-nominal : la demande UTE produit une réponse en file d'envoi |
| UC6-nominal | AC7 | API | UC6-nominal : la boucle se termine en moins de 1 s |
| UC6-A1 | — | API | UC6-A1 : arrêt demandé avant le démarrage de la boucle |
| UC6-A2 | — | API | UC6-A2 : un second arrêt est sans effet |
| UC7-nominal | AC11 | E2E | UC7-nominal : les 3 projets ciblent net10.0 |
| UC7-nominal | AC12 | E2E | UC7-nominal : aucun paquet vulnérable listé |

## Écarts
- AC manquant: UC1-E1, UC4-E2 — une erreur d'envoi ou de port arrête le communicateur (Data).
- AC manquant: UC2-E2, UC3-E1 — absence de résultat pour un profil inconnu (Unchanged).
- AC manquant: UC3-E2, UC4-E1 — catalogue illisible hors décodage (R2) ; AC3 ne vérifie que le premier décodage.
- AC manquant: UC2-A1 — un `EEP.xml` différent dans le répertoire de lancement est ignoré (A1) ; AC2 part d'un répertoire vide.
- AC manquant: UC2-A2 — deux chargements simultanés du catalogue (Data).
- AC manquant: UC6-A1 — arrêt avant l'exécution de la boucle (R5) ; AC7 ne couvre que l'arrêt pendant.
- AC manquant: UC6-A2 — second arrêt sans effet et paquets en attente non envoyés (A3).
- Acteur Propriétaire sans ligne d'autorisation : déduit de Unchanged (« seul utilisateur »).
- UC7 traduit NFR1 et NFR2 (vérification de la solution, pas un comportement de la bibliothèque) ; NFR3 à NFR5 sans AC.
- La règle `communication-radio-R4` cite « demande UTE sans Base ID connu → aucune réponse », absent de la spec : aucun scénario dérivé.

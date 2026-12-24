---
name: architecture-baseline
description: Style d'architecture détecté (bibliothèque de protocole en couches), règles R1-R7 et pièges à connaître avant de planifier une fonctionnalité Enocean
metadata:
  type: project
---

Référence `inferred` le 2026-12-22 (ONBOARD-20261222), aucun ADR à cette date. Détail et preuves : `.factory/arch-check.md`.

**Style** : bibliothèque de protocole en couches techniques (portage de kipe/enocean), hôte console de démonstration. Ni VSA, ni Clean, ni DDD : ne pas imposer ces styles à `Enocean.Core`.
Sens : `Communicators → Packets → EEps → racine (Constants, Utils, CRC8, StateItem)` ; hôtes et tests → `Core`.

**Règles**
- R1 `Core` ne dépend d'aucun hôte ; pas de logique de protocole dans un hôte.
- R2 sens ci-dessus ; `System.IO.Ports` seulement dans `Communicators`.
- R3 pas d'état statique modifiable ; catalogue EEP chargé une fois, lecture seule.
- R4 `Communicator` = frontière entre threads : files sûres, aucune exception perdue.
- R5 référence = comportement Python ; écart voulu et testé.
- R6 pas d'état interne modifiable dans l'API publique.
- R7 résultats indépendants de la culture et du répertoire courant.

**Conventions** : pas de DI, dispatch, Result ni validation ; `ILogger?` optionnel en paramètre ; `ArgumentException` sur arguments invalides ; analyse = `PARSE_RESULT` + tuple. Tests MSTest, trames en octets littéraux.

**Pièges**
- `Packet` appelle `Parse()` (virtuel) dans son constructeur : dans une sous-classe, initialiser par initialiseur de propriété, jamais dans le corps du constructeur (il écraserait les valeurs analysées).
- État au 2026-12-23, à revérifier dans le code : H1 à H4 livrés par SPEC-001 ; M1, M3 et M8 planifiés par SPEC-002 ; M2 et M4 à M7 dans la tranche suivante.
- `Communicator.Transmit` est public : un signal porté par `Send` seul est contourné par `Transmit.Enqueue`.
- `ShortFrameTest` exerce la réponse UTE par un communicateur avec callback : changer le défaut de `TeachIn` peut vider ce test sans le faire échouer.
- `fx run lint` est incrémental ; `fx run lint --no-incremental` fait le contrôle complet (fx transmet les arguments).
- Preuve « rouge avant » d'un écart de CI : workflow et correction en deux commits distincts ; le push est une étape soumise à l'accord de l'utilisateur, pas une tâche.
- Les tests `[Timeout(100)]` comptent sur `new EEP()` dans `ClassInitialize` pour précharger `EEP.xml` : ce constructeur doit rester un chargement immédiat.
- MSTest 4 ignore sans erreur le texte de `[TestMethod("…")]` : mettre l'ID d'AC dans le nom de la méthode.
- Livraison en plusieurs PR : `/factory:ship` refuse un `status.md` incomplet ; prévoir les lots et le mode d'ouverture dès le plan (SPEC-001).
- Une tâche qui laisse la gate rouge bloque `/factory:build` : regrouper les corrections nécessaires à une gate verte.

**Why:** l'usine a besoin d'une référence stable, le dépôt n'en documente aucune.
**How to apply:** partir de ces règles pour tout plan ; un nouvel hôte (API) est un projet séparé dont le style se décide par ADR. Un ADR accepté prime sur cette note.

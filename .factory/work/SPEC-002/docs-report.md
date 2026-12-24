# Docs — SPEC-002
Date: 2026-12-24T07:52:53Z | Base: 01bc4f4304a21c50ffc687f1bfc79ba3564789c1..HEAD | Fichiers mis à jour: 5 | Écarts: 5

## Fichiers mis à jour
- `README.md` — une réponse lue pendant l'écriture de la commande est retenue ; la demande sans Base ID se renouvelle.
- `Enocean.Core/Communicators/Communicator.cs` — commentaires XML seuls : `Stop()` termine la demande en cours ; `RequestBaseIdAsync()` précise la réponse lue pendant l'écriture et la nouvelle demande après `null`.
- `Enocean.Core/Communicators/SerialCommunicator.cs` — commentaire XML seul : avec un callback, `TeachIn` vaut `false` par défaut.
- `docs/usecases/SPEC-002-corriger-ecarts-moyens.md` — ajout de UC9-A6 (Base ID fixé à la main) et UC9-E5 (resynchronisation), décidés en revue.
- `docs/specs/SPEC-002-corriger-ecarts-moyens.md` — ajout de la section `## Écarts implémentation`.

## Écarts implémentation
- AC16 — Base ID rendu après la réponse / la première trame lue après une resynchronisation ne termine pas la demande (`Enocean.Core/Communicators/Communicator.cs:265`).
- AC19 — sans réponse valide, fin sans Base ID / un Base ID fixé à la main termine la demande avec sa valeur (`Enocean.Core/Communicators/Communicator.cs:418`).
- communication-radio-R6 — sans réponse valide, fin sans Base ID / la règle ne dit pas que la valeur fixée à la main l'emporte (`Enocean.Core/Communicators/Communicator.cs:418`).
- communication-radio-R1 — rejet d'une trame complète à somme invalide / en-tête vérifié sans attendre le corps, trame incomplète abandonnée après 100 ms de silence (`Enocean.Core/Packets/Packet.cs:150`, `Enocean.Core/Communicators/SerialCommunicator.cs:85`).
- communication-radio-R4 (texte repris par R8) — comportement de la référence Python / trames trop courtes rejetées, dont RPS, 1BS et 4BS de moins de 7 octets (`Enocean.Core/Packets/Packet.cs:220`).

## Règles métier
rules-check: active 10, untested 10, unknown 0, obsolete 0
untested: communication-radio-R1 communication-radio-R2 communication-radio-R3 communication-radio-R4 communication-radio-R5 communication-radio-R6 communication-radio-R7 communication-radio-R8 profils-equipements-R1 profils-equipements-R2
- Preuves: 0 lignes de SPEC-002 renseignées (`docs/domains/communication-radio/regles-metier.md`) : aucun test ni code ne cite les identifiants de règle.
- R1 et R4 non corrigées : le rôle de documentation ne peut modifier que la cellule Preuves des règles de SPEC-002. Formulations proposées, à valider par l'analyste :
  - R1, à ajouter : « La somme de contrôle de l'en-tête est vérifiée sans attendre le corps de la trame ; une trame incomplète est abandonnée après 100 ms de silence. »
  - R4 et R8, à ajouter : « Les trames trop courtes pour leur type sont rejetées, dont les trames RPS, 1BS et 4BS de moins de 7 octets de données. »
  - R6, à ajouter : « Un Base ID fixé à la main l'emporte et termine la demande en cours avec sa valeur. »

## Rétro-spec
Pas de docs/retro-spec/

## Éléments sans doc
- `SerialCommunicator.Run()` — l'attente au repos ne change pas le contrat d'appel.
- `CLAUDE.md`, `docs/glossary.md` — déjà à jour dans la branche.
- AC24 — non prouvé (attend une exécution GitHub Actions) ; la mention de la construction sous Linux décrit le workflow, pas son résultat.

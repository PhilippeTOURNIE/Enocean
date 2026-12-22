# Docs — SPEC-001
Date: 2026-12-22T15:32:06Z | Base: b2587b069243a93c754f4f2d5164fb9c6236cbd1..HEAD | Fichiers mis à jour: 6 | Écarts: 0

## Fichiers mis à jour
- `README.md` — socle .NET 10, catalogue embarqué, rejet des trames invalides, files et arrêt du communicateur
- `Enocean.Core/Communicators/Communicator.cs` — commentaires XML de `Transmit`, `Receive`, `StopFlag`, `Stop`, `Parse`
- `Enocean.Core/Communicators/SerialCommunicator.cs` — commentaires XML des membres protégés `HandleDataReceived`, `ReadAvailable`, `WriteFrame`
- `Enocean.Core/EEps/EEP.cs` — commentaires XML de `FindProfil`, `GetValues`, `SetValues` (erreur de catalogue)
- `Enocean.Core/EEps/EEPDiscover.cs` — commentaires XML des deux surcharges de `DiscoverFromRorg`
- `Enocean.Core/Packets/Packet.cs` — commentaires XML de `SelectEEP`, `ParseEEP`, `SetEEP`

## Écarts implémentation
None.

## Règles métier
rules-check: active 6, untested 6, unknown 0, obsolete 0
untested: communication-radio-R1 communication-radio-R2 communication-radio-R3 communication-radio-R4 profils-equipements-R1 profils-equipements-R2
- Preuves: 0 lignes de SPEC-001 renseignées (`fx rules-check --refs` ne relève aucun test ni code citant ces ID ; les cellules restent à `—`)

## Rétro-spec
Pas de docs/retro-spec/

## Éléments sans doc
- `CLAUDE.md`, `docs/glossary.md` — déjà mis à jour dans le diff
- `Enocean.Console/`, `Enocean.Test/` — démonstrateur et tests, aucune API publique de la bibliothèque
- `Enocean.Core/Enocean.Core.csproj` — effet visible décrit dans `README.md`

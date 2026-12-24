# Preuves SPEC-002

## M8 — chemins de projet à la casse exacte (AC24)
- Rouge (avant correction) : `UC11_ProjectPaths_MatchTheCaseOnDisk` échoue, 3 chemins (`Enocean.core\Enocean.Core.csproj` 1 fois dans la solution, 2 fois en `ProjectReference`).
- Vert (après correction) : même test réussi ; `fx run test` 260/260.
- Rouge sous Linux (commit 816d9c1, avant correction) : échec, projet `Enocean.core/Enocean.Core.csproj` introuvable (MSB3202) — https://github.com/PhilippeTOURNIE/Enocean/actions/runs/51540554744
- Vert sous Linux (commit 6fe2b7b, après correction) : 0 erreur, 0 avertissement — https://github.com/PhilippeTOURNIE/Enocean/actions/runs/51540657063

## M1 — boucle de traitement au repos (AC13)
- Rouge (avant correction) : `AC13_Run_EmptySendQueueForFiveSeconds_UsesLessThan250MillisecondsOfProcessorTime` échoue, 5,03 s de temps processeur pour 5 s au repos (borne : 250 ms) ; AC14 et `UC8_Stop_AtRest_…` réussis (non-régression).
- Vert (après correction) : même test réussi ; `fx run test` 264/264.
- Mesure corrigée pendant T4 : AC13 compte le temps processeur du seul thread de la boucle (le total du processus incluait la compilation JIT : 328 ms au premier lancement, boucle à 0 ms). Même test sur la boucle antérieure à T3 : échec, 5 s.

## M3 — demande du Base ID (AC16, AC18, AC23)
- Rouge (`RequestBaseIdAsync()` provisoire rendant `Task.FromResult(BaseId)` avec l'ancien getter) : 9 tests de `BaseIdRequestTest` sur 9 en échec, dont `AC16_UC9_…` (avec callback et boucle active, Base ID absent au lieu de `FF:87:CA:00`), `AC18_UC9_…` (demande déjà terminée au lieu de rester en cours) et `AC23_UC9_A2_…` (expiration après 5 s avec des paquets en file).
- Vert (après correction) : `BaseIdRequestTest`, `CommunicatorTest` et `ReferenceBehaviourTest` 37/37 ; `fx run test` 271/271.

## M3 — fin de la demande à 10 s ou à l'arrêt (AC19, AC20, AC21)
- Rouge (avant correction, horloge simulée) : 8 cas échouent parce que la demande ne se termine pas : `AC19_UC9_E1_…`, `AC19_UC9_E2_…`, `UC9_E2_…` (3 et 5 octets), `AC20_UC9_E3_…`, `UC9_E3_…`, `UC9_E4_…` et `AC21_UC9_A3_…`.
- Vert (après correction) : `BaseIdRequestTest`, `InterByteTimeoutTest` et `ReceptionLogTest` 33/33 ; `fx run test` 279/279, sans seuil relevé.

## R5 — apprentissage UTE avec un callback sur activation explicite (AC25, AC26)
- Rouge (avant correction) : `AC25_UC10_E1_…` échoue, 1 réponse mise en file d'envoi au lieu de 0 ; `AC26_UC10_…` (2 cas) et `UC10_E2_…` réussis (non-régression).
- Vert (après correction) : `TeachInTest`, `ShortFrameTest` et `ReferenceBehaviourTest` 24/24 ; `fx run test` 283/283 ; lint et format-check réussis.

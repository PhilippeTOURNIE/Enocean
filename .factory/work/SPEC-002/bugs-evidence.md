# Preuves SPEC-002

## M8 — chemins de projet à la casse exacte (AC24)
- Rouge (avant correction) : `UC11_ProjectPaths_MatchTheCaseOnDisk` échoue, 3 chemins (`Enocean.core\Enocean.Core.csproj` 1 fois dans la solution, 2 fois en `ProjectReference`).
- Vert (après correction) : même test réussi ; `fx run test` 260/260.
- Construction Linux locale non exécutée (démon Docker arrêté) : preuve de AC24 à obtenir en E1.

## M1 — boucle de traitement au repos (AC13)
- Rouge (avant correction) : `AC13_Run_EmptySendQueueForFiveSeconds_UsesLessThan250MillisecondsOfProcessorTime` échoue, 5,03 s de temps processeur pour 5 s au repos (borne : 250 ms) ; AC14 et `UC8_Stop_AtRest_…` réussis (non-régression).
- Vert (après correction) : même test réussi ; `fx run test` 264/264.

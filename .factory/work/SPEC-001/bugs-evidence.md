# SPEC-001 — Preuve des bugs (rouge avant correction, vert après, ou écart justifié selon A10)

- T3, H4 (partie arrêt), avant correction : `AC7_Stop_WhileRunning_…` et `UC6_A1_Stop_BeforeRun_…` (`SerialCommunicatorTest`) passent 10 fois sur 10 (net8.0, Debug). L'arrêt ne se reproduit pas comme bug ; les deux tests restent dans T3 comme filet. La concurrence sur les files reste à prouver en T9.

# SPEC-001 — Preuve des bugs (rouge avant correction, vert après, ou écart justifié selon A10)

- T3, H4 (partie arrêt), avant correction : `AC7_Stop_WhileRunning_…` et `UC6_A1_Stop_BeforeRun_…` (`SerialCommunicatorTest`) passent 10 fois sur 10 (net8.0, Debug). L'arrêt ne se reproduit pas comme bug ; les deux tests restent dans T3 comme filet. La concurrence sur les files reste à prouver en T9.
- T6, H1, avant correction : `AC1_UC1_A1_Parse_CorruptedThenIntactFrame_…` (`CommunicatorTest`, somme de contrôle des données puis de l'en-tête) expire après 1000 ms (boucle infinie reproduite) ; `UC1_Parse_CallbackThrows_…` échoue (trame relivrée au callback). Après correction : les 3 cas passent.
- T7, H3, avant correction : `AC4_UC3_DiscoverFromRorg_SecondPacket…` (`DiscoveryTest`, les 2 surcharges) échouent (`null` au second paquet). Après correction : les 2 passent.
- T7, profil inconnu (R6), avant correction : `UC2_E2_ParseEep_UnknownProfileAfterKnownOne_ReturnsNoValue`, `[Ignore]` retiré, échoue (1 valeur de l’ancien profil au lieu de 0). Après correction : passe.

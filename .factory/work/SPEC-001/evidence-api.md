## Preuve AC — SPEC-001 — API — dotnet-test-engineer — 2026-12-22
| AC | Test (fichier::nom) | Résultat |
|---|---|---|
| AC1 | `Enocean.Test/CommunicatorTest.cs::[AC1] AC1_UC1_A1_Parse_CorruptedThenIntactFrame_DeliversOnlyTheIntactPacket` | passe |
| AC1 | `Enocean.Test/CommunicatorTest.cs::[AC1] AC1_UC1_A1_Parse_CorruptedFrameAlone_DeliversNothing` | passe |
| AC1 | `Enocean.Test/CommunicatorTest.cs::[AC1] AC1_UC1_Parse_IntactFrame_DeliversItOnceToTheCallback` | passe |
| AC2 | `Enocean.Test/EepCatalogTest.cs::[AC2] AC2_UC2_ParseEep_FromEmptyDirectory_ReturnsRawTemperature` | passe |
| AC3 | `Enocean.Test/EepCatalogTest.cs::[AC3] UC2_E1_ParseEep_TruncatedCatalogue_ThrowsNamingEepXml` | passe |
| AC4 | `Enocean.Test/DiscoveryTest.cs::[AC4] AC4_UC3_DiscoverFromRorg_SecondPacketKnownProfile_ReturnsFuncAndTypeDescriptions` | passe |
| AC5 | `Enocean.Test/CommunicatorConcurrencyTest.cs::[AC5] AC5_UC4_A1_Send_FromFourThreadsWhileRunning_WritesEachPacketOnceInSenderOrder` | passe |
| AC6 | `Enocean.Test/CommunicatorConcurrencyTest.cs::[AC6] AC6_UC1_A2_Parse_WhileAnotherThreadConsumes_DeliversEachPacketOnce` | passe |
| AC7 | `Enocean.Test/SerialCommunicatorTest.cs::[AC7] AC7_Stop_WhileRunning_RunEndsWithinOneSecond` | passe |
| AC8 | `Enocean.Test/ReferenceBehaviourTest.cs::[AC8] AC8_ParseEep_ReferenceFrameWithA50205_ReturnsTemperature` | passe |
| AC9 | `Enocean.Test/ReferenceBehaviourTest.cs::[AC9] AC9_Create_A50205Temperature_BuildsReferenceBytes` | passe |
| AC10 | `Enocean.Test/ReferenceBehaviourTest.cs::[AC10] AC10_Parse_UteTeachInAfterBaseIdRead_QueuesOneResponse` | passe |
| AC11 | `Enocean.Test/SolutionBaselineTest.cs::[AC11] AC11_Project_TargetsNet10` (3 projets) | passe |
| AC12 | `Enocean.Test/SolutionBaselineTest.cs::[AC12] AC12_RestoredSolution_HasNoVulnerablePackage` | passe |
Non prouvés : aucun

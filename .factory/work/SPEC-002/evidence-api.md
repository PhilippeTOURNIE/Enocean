## Preuve AC — SPEC-002 — API — dotnet-test-engineer — 2026-12-23
| AC | Test (fichier::nom) | Résultat |
|---|---|---|
| AC13 | `Enocean.Test/SerialCommunicatorTest.cs::[AC13] AC13_Run_EmptySendQueueForFiveSeconds_UsesLessThan250MillisecondsOfProcessorTime` | passe |
| AC14 | `Enocean.Test/SerialCommunicatorTest.cs::[AC14] AC14_Run_PacketDepositedAfterOneSecondAtRest_IsWrittenWithin100Milliseconds` (2 cas) | passe |
| AC16 | `Enocean.Test/BaseIdRequestTest.cs::[AC16] AC16_UC9_RequestBaseIdAsync_WithCallbackAndRunningLoop_ReturnsTheModuleBaseId` | passe |
| AC18 | `Enocean.Test/BaseIdRequestTest.cs::[AC18] AC18_UC9_RequestBaseIdAsync_SilentModule_ReturnsAtOnceAndStaysPending` | passe |
| AC19 | `Enocean.Test/BaseIdRequestTest.cs::[AC19] AC19_UC9_E1_RequestBaseIdAsync_SilentModule_EndsWithoutBaseIdAtTenSeconds` | passe |
| AC19 | `Enocean.Test/BaseIdRequestTest.cs::[AC19] AC19_UC9_E2_RequestBaseIdAsync_ErrorResponse_EndsWithoutBaseIdAtTenSeconds` (2 cas) | passe |
| AC20 | `Enocean.Test/BaseIdRequestTest.cs::[AC20] AC20_UC9_E3_Stop_WithAPendingRequest_EndsItWithoutBaseId` | passe |
| AC21 | `Enocean.Test/BaseIdRequestTest.cs::[AC21] AC21_UC9_A3_RequestBaseIdAsync_AfterALateResponse_AsksAgainAndGivesTheNewBaseId` | passe |
| AC22 | `Enocean.Test/BaseIdRequestTest.cs::[AC22] AC22_UC9_A1_RequestBaseIdAsync_BaseIdAlreadyObtained_SendsNoNewRequest` | passe |
| AC23 | `Enocean.Test/BaseIdRequestTest.cs::[AC23] AC23_UC9_A2_RequestBaseIdAsync_WithoutCallback_KeepsEveryPacketInOrder` | passe |
| AC25 | `Enocean.Test/TeachInTest.cs::[AC25] AC25_UC10_E1_CallbackWithoutExplicitTeachIn_QueuesNoResponse` | passe |
| AC25 | `Enocean.Test/TeachInTest.cs::[AC25] AC25_UC10_E1_SerialCommunicatorWithCallback_QueuesNoResponse` | passe |
| AC26 | `Enocean.Test/TeachInTest.cs::[AC26] AC26_UC10_CallbackWithExplicitTeachIn_QueuesOneResponseToTheSender` (2 cas) | passe |
Non prouvés : AC24 [E2E] — non prouvé : la preuve attendue est une exécution GitHub Actions (`.github/workflows/build.yml`) après un push non encore autorisé. Le test local `UC11_ProjectPaths_MatchTheCaseOnDisk` (trait AC24) ne vérifie que la casse des chemins de projet, pas la construction sous Linux.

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
| AC24 | `.github/workflows/build.yml::[AC24] AC24 - restaure et construit enocean.api.sln sous Linux` (GitHub Actions, commit 6fe2b7b, 0 erreur, 0 avertissement : https://github.com/PhilippeTOURNIE/Enocean/actions/runs/51540657063) | passe |
Non prouvés : aucun

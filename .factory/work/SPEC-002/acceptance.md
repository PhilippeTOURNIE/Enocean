# Recette PO — SPEC-002
Date: 2026-12-24T08:25Z | Base: 01bc4f4304a21c50ffc687f1bfc79ba3564789c1..HEAD | Item: docs/backlog/SPEC-002-corriger-ecarts-moyens.md | Verdict: ACCEPT-WITH-NOTES
ACs prouvés: 12/12 | Tests: 297/297 (fx run test)
Cas d'utilisation: docs/usecases/SPEC-002-corriger-ecarts-moyens.md — scénarios prouvés 11/17

## Couverture AC → test
AC15 et AC17 sont retirés de la spec.

| AC | Test (fichier:ligne) | Résultat |
|---|---|---|
| AC13 | `Enocean.Test/SerialCommunicatorTest.cs:132` AC13_Run_EmptySendQueueForFiveSeconds_UsesLessThan250MillisecondsOfProcessorTime | passe |
| AC14 | `Enocean.Test/SerialCommunicatorTest.cs:152` AC14_Run_PacketDepositedAfterOneSecondAtRest_IsWrittenWithin100Milliseconds | passe |
| AC16 | `Enocean.Test/BaseIdRequestTest.cs:43` AC16_UC9_RequestBaseIdAsync_WithCallbackAndRunningLoop_ReturnsTheModuleBaseId | passe |
| AC18 | `Enocean.Test/BaseIdRequestTest.cs:72` AC18_UC9_RequestBaseIdAsync_SilentModule_ReturnsAtOnceAndStaysPending | passe |
| AC19 | `Enocean.Test/BaseIdRequestTest.cs:239` AC19_UC9_E1_… ; `:258` AC19_UC9_E2_… | passe |
| AC20 | `Enocean.Test/BaseIdRequestTest.cs:274` AC20_UC9_E3_Stop_WithAPendingRequest_EndsItWithoutBaseId | passe |
| AC21 | `Enocean.Test/BaseIdRequestTest.cs:325` AC21_UC9_A3_RequestBaseIdAsync_AfterALateResponse_AsksAgainAndGivesTheNewBaseId | passe |
| AC22 | `Enocean.Test/BaseIdRequestTest.cs:88` AC22_UC9_A1_RequestBaseIdAsync_BaseIdAlreadyObtained_SendsNoNewRequest | passe |
| AC23 | `Enocean.Test/BaseIdRequestTest.cs:109` AC23_UC9_A2_RequestBaseIdAsync_WithoutCallback_KeepsEveryPacketInOrder | passe |
| AC24 | `Enocean.Test/SolutionBaselineTest.cs:52` UC11_ProjectPaths_MatchTheCaseOnDisk ; `.github/workflows/build.yml` (construction Linux) | passe |
| AC25 | `Enocean.Test/TeachInTest.cs:103` AC25_UC10_E1_CallbackWithoutExplicitTeachIn_QueuesNoResponse ; `:122` AC25_UC10_E1_SerialCommunicatorWithCallback_QueuesNoResponse | passe |
| AC26 | `Enocean.Test/TeachInTest.cs:138` AC26_UC10_CallbackWithExplicitTeachIn_QueuesOneResponseToTheSender | passe |

AC24, construction Linux (GitHub Actions, pages consultées pendant la recette, journaux détaillés non consultés) :
- avant correction, commit 816d9c1 : échec — https://github.com/PhilippeTOURNIE/Enocean/actions/runs/51540554744
- après correction, commit 6fe2b7b : succès — https://github.com/PhilippeTOURNIE/Enocean/actions/runs/51540657063

## Cas d'utilisation
| UC | Nominal | Alternatives | Exceptions | Verdict |
|---|---|---|---|---|
| UC8 | prouvé — UC8-nominal: `Enocean.Test/SerialCommunicatorTest.cs:132`, `:152`, `:184`, `:208` | aucune | aucune | accepté |
| UC9 | prouvé — UC9-nominal: `Enocean.Test/BaseIdRequestTest.cs:43`, `:72` | 3/6 — UC9-A1: `:88`; UC9-A2: `:109`; UC9-A3: `:325`; UC9-A4: écart métier (tests `:133`, `:159`); UC9-A5: écart métier (test `:204`); UC9-A6: écart métier, aucun test portant l'ID | 3/5 — UC9-E1: `:239`; UC9-E2: `:258`, `:266`; UC9-E3: `:274`, `:293`; UC9-E4: écart métier (test `:309`); UC9-E5: écart métier, aucun test portant l'ID | écart |
| UC10 | prouvé — UC10-nominal: `Enocean.Test/TeachInTest.cs:138` | aucune | 1/2 — UC10-E1: `:103`, `:122`; UC10-E2: écart métier (test `:177`) | écart |
| UC11 | prouvé — UC11-nominal: `Enocean.Test/SolutionBaselineTest.cs:52` | aucune | aucune | accepté |

## Hors-scope
Aucun franchissement.

## Indicateur de succès
Tranche MVP, mesurable dès maintenant et atteinte avant l'échéance du 2027-06-30 : 3/3 écarts (M1, M3, M8) corrigés, chacun avec un contrôle en échec avant correction (`.factory/work/SPEC-002/bugs-evidence.md`).
- M1 : moins de 250 ms de temps processeur sur 5 s au repos (AC13).
- M3 : Base ID obtenu moins de 1 s après la réponse, avec callback (AC16) et sans (AC23).
- M8 : construction réussie sous Linux (AC24).

L'indicateur d'ensemble (8/8) reste ouvert : M2 et M4 à M7 relèvent de la tranche suivante.

## Notes
- Écarts métier : UC9-A4, UC9-A5, UC9-A6, UC9-E4, UC9-E5 et UC10-E2 n'ont aucun AC. UC9-E2 n'en a qu'un partiel (AC19 ne couvre pas un succès de taille différente de 4 octets).
- Nommage des tests : les comportements UC9-A6 et UC9-E5 sont testés (`Enocean.Test/BaseIdRequestTest.cs`) mais sous les IDs UC9-nominal et UC9-E2.
- La section « Écarts implémentation » de la spec garde deux écarts aux AC16 et AC19 (réponse lue après une resynchronisation ; Base ID fixé à la main pendant la demande). Les tests de ces AC passent dans les conditions de leur Given ; le propriétaire doit confirmer qu'il accepte ces deux comportements.
- Les bornes de temps des AC13, AC16, AC18, AC19, AC20 et AC22 ne sont pas validées par le demandeur (A15).
- AC13 et AC14 mesurent des durées réelles : leur résultat peut dépendre de la charge du poste.
- Les règles communication-radio-R5 à R8 sont encore au statut « proposée ».
- NFR2 : `fx gate` vert sur le poste pendant la recette. Aucun essai sur matériel (hors périmètre).

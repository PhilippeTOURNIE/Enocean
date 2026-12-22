# Recette PO — SPEC-001
Date: 2026-12-22T16:17:07Z | Base: b2587b069243a93c754f4f2d5164fb9c6236cbd1..HEAD | Item: docs/backlog/SPEC-001-refactoring-fiabilite-dependances.md | Verdict: ACCEPT-WITH-NOTES
ACs prouvés: 12/12 | Tests: 92/92 (fx run test)
Cas d'utilisation: docs/usecases/SPEC-001-refactoring-fiabilite-dependances.md — scénarios prouvés 12/21

## Couverture AC → test
| AC | Test (fichier:ligne) | Résultat |
|---|---|---|
| AC1 | `Enocean.Test/CommunicatorTest.cs:135` AC1_UC1_Parse_IntactFrame_DeliversItOnceToTheCallback<br>`Enocean.Test/CommunicatorTest.cs:156` AC1_UC1_A1_Parse_CorruptedFrameAlone_DeliversNothing<br>`Enocean.Test/CommunicatorTest.cs:176` AC1_UC1_A1_Parse_CorruptedThenIntactFrame_DeliversOnlyTheIntactPacket | passe |
| AC2 | `Enocean.Test/EepCatalogTest.cs:25` AC2_UC2_ParseEep_FromEmptyDirectory_ReturnsRawTemperature | passe |
| AC3 | `Enocean.Test/EepCatalogTest.cs:85` UC2_E1_ParseEep_TruncatedCatalogue_ThrowsNamingEepXml<br>`Enocean.Test/EepCatalogTest.cs:100` UC2_E1_ParseEep_TruncatedCatalogueWithoutProfile_ThrowsNamingEepXml | passe |
| AC4 | `Enocean.Test/DiscoveryTest.cs:75` AC4_UC3_DiscoverFromRorg_SecondPacketKnownProfile_ReturnsFuncAndTypeDescriptions<br>`Enocean.Test/DiscoveryTest.cs:90` AC4_UC3_DiscoverFromRorg_SecondPacketKnownRorg_ReturnsSameResultAsFirstPacket | passe |
| AC5 | `Enocean.Test/CommunicatorConcurrencyTest.cs:13` AC5_UC4_A1_Send_FromFourThreadsWhileRunning_WritesEachPacketOnceInSenderOrder | passe |
| AC6 | `Enocean.Test/CommunicatorConcurrencyTest.cs:53` AC6_UC1_A2_Parse_WhileAnotherThreadConsumes_DeliversEachPacketOnce | passe |
| AC7 | `Enocean.Test/SerialCommunicatorTest.cs:20` AC7_Stop_WhileRunning_RunEndsWithinOneSecond | passe |
| AC8 | `Enocean.Test/ReferenceBehaviourTest.cs:30` AC8_ParseEep_ReferenceFrameWithA50205_ReturnsTemperature | passe |
| AC9 | `Enocean.Test/ReferenceBehaviourTest.cs:46` AC9_Create_A50205Temperature_BuildsReferenceBytes | passe |
| AC10 | `Enocean.Test/ReferenceBehaviourTest.cs:68` AC10_Parse_UteTeachInAfterBaseIdRead_QueuesOneResponse | passe |
| AC11 | `Enocean.Test/SolutionBaselineTest.cs:16` AC11_Project_TargetsNet10 (3 cas) | passe |
| AC12 | `Enocean.Test/SolutionBaselineTest.cs:29` AC12_RestoredSolution_HasNoVulnerablePackage | passe |

## Cas d'utilisation
| UC | Nominal | Alternatives | Exceptions | Verdict |
|---|---|---|---|---|
| UC1 | prouvé — UC1-nominal: `Enocean.Test/CommunicatorTest.cs:135` AC1_UC1_Parse_IntactFrame_DeliversItOnceToTheCallback; `Enocean.Test/SerialCommunicatorTest.cs:106` UC1_HandleDataReceived_IntactFrame_QueuesPacket | 2/2 — UC1-A1: `Enocean.Test/CommunicatorTest.cs:156` et `:176`; UC1-A2: `Enocean.Test/CommunicatorConcurrencyTest.cs:53` | 0/1 — UC1-E1: écart métier (test présent : `Enocean.Test/SerialCommunicatorTest.cs:119`) | écart |
| UC2 | prouvé — UC2-nominal: `Enocean.Test/ReferenceBehaviourTest.cs:30` | 1/2 — UC2-A1: `Enocean.Test/EepCatalogTest.cs:25` et `:41`; UC2-A2: écart métier (test présent : `Enocean.Test/EepCatalogTest.cs:57`) | 1/2 — UC2-E1: `Enocean.Test/EepCatalogTest.cs:85`, `:100`, `:148`; UC2-E2: écart métier (tests présents : `Enocean.Test/ReferenceBehaviourTest.cs:109`, `:128`, `:142`) | écart |
| UC3 | prouvé — UC3-nominal: `Enocean.Test/DiscoveryTest.cs:75` | aucune | 0/2 — UC3-E1: écart métier (tests présents : `Enocean.Test/DiscoveryTest.cs:108`, `:126`); UC3-E2: écart métier (test présent : `Enocean.Test/EepCatalogTest.cs:113`) | écart |
| UC4 | prouvé — UC4-nominal: `Enocean.Test/ReferenceBehaviourTest.cs:46`; `Enocean.Test/SerialCommunicatorTest.cs:73` | 1/1 — UC4-A1: `Enocean.Test/CommunicatorConcurrencyTest.cs:13` | 0/2 — UC4-E1: écart métier (test présent : `Enocean.Test/EepCatalogTest.cs:128`); UC4-E2: écart métier (test présent : `Enocean.Test/SerialCommunicatorTest.cs:92`) | écart |
| UC5 | prouvé — UC5-nominal: `Enocean.Test/ReferenceBehaviourTest.cs:68` | aucune | aucune | accepté |
| UC6 | prouvé — UC6-nominal: `Enocean.Test/SerialCommunicatorTest.cs:20` | 0/2 — UC6-A1: écart métier (test présent : `Enocean.Test/SerialCommunicatorTest.cs:37`); UC6-A2: écart métier (test présent : `Enocean.Test/SerialCommunicatorTest.cs:53`) | aucune | écart |
| UC7 | prouvé — UC7-nominal: `Enocean.Test/SolutionBaselineTest.cs:16` et `:29` | aucune | aucune | accepté |

## Hors-scope
Aucun franchissement.

Trois corrections ajoutées après le build, à la demande du propriétaire, ne sont pas comptées comme franchissements : rejet des trames trop courtes sans interruption de la réception, correction du profil A5-13-01 du catalogue, blocage d'un test. Les écarts M1 à M8 relèvent de SPEC-002.

## Indicateur de succès
Indicateur du backlog (échéance 2027-03-31), en grande partie mesurable dès maintenant :
- tests en réussite : 92/92, aucun ignoré (base : 39/39) ;
- bugs graves couverts par un test en échec avant correction : 4/4, d'après le relevé de preuves du build (les états antérieurs n'ont pas été rejoués en recette) ; une partie de H4 (prise en compte de l'arrêt entre traitements) n'a pas été reproduite et fait l'objet d'une justification écrite (A10) ;
- dépendances vulnérables, transitives incluses : 0 (AC12) ;
- contrôle qualité réussi avec 0 avertissement : non mesuré par cette recette.

## Notes
- Écarts métier : 9 scénarios sans AC (UC1-E1, UC2-A2, UC2-E2, UC3-E1, UC3-E2, UC4-E1, UC4-E2, UC6-A1, UC6-A2). Chacun a un test qui passe ; aucun scénario nominal n'est concerné.
- NFR4 (contrôle qualité réussi, 0 avertissement) n'a pas d'AC et la recette n'a lancé que les tests : à confirmer par le contrôle final avant livraison.
- NFR3 (paquets Microsoft en 10.x, autres en dernière version stable) n'a pas d'AC et n'a pas été vérifiée par cette recette.
- La preuve d'AC12 dépend de l'accès à la source de paquets : hors ligne, le test est non concluant et n'apporte aucune preuve.
- La spec indique un catalogue au contenu inchangé : la correction du profil A5-13-01, demandée ensuite, s'en écarte. La spec ne décrit pas non plus le rejet des trames trop courtes. À reporter dans la spec.

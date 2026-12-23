# Fiabiliser la bibliothèque EnOcean sur un socle supporté, sans régression
## Contexte
La bibliothèque de communication EnOcean repose sur un socle qui n'est plus supporté depuis novembre 2026 et sur des dépendances en retard, dont certaines vulnérables. Quatre bugs graves, déduits de l'analyse et pas encore reproduits, menacent la réception des messages, la lecture et la découverte des profils et l'arrêt : son propriétaire ne peut pas compter sur elle dans la durée.
## User story
En tant que propriétaire du dépôt, je veux une bibliothèque fiabilisée sur un socle supporté, afin de compter sur elle dans la durée : 4 bugs graves sur 4 (reproduits) couverts par un test, 0 dépendance vulnérable et 100 % de tests réussis au 31/03/2027.
## Critères d'acceptation
- AC1 [API] (R1): Given un communicateur avec callback ayant reçu la trame `55 00 0A 07 01 EB A5 00 00 55 08 01 81 B7 44 00 01 FF FF FF FF 2D 00 75` altérée (dernier octet `00`, ou octet `EB` remplacé par `00`) suivie de la même trame intacte, When la réception est analysée, Then l'analyse se termine en moins de 1 s, le callback ayant reçu exactement 1 paquet.
- AC2 [API] (R2): Given un processus lancé depuis un répertoire vide, sans `EEP.xml`, When la trame intacte d'AC1 est décodée avec le profil A5-02-05, Then le résultat contient `TMP` avec la valeur brute 85.
- AC3 [API] (R2): Given un catalogue des profils au contenu tronqué, When un premier décodage est demandé, Then l'appelant reçoit une erreur qui nomme `EEP.xml`, sans résultat de décodage.
- AC4 [API] (R3): Given un premier paquet déjà créé dans le processus, When la découverte RPS, func 0x01, type 0x01 est demandée à un second paquet, Then le résultat est `Switch Buttons  Push Button`.
- AC5 [API] (R4): Given 4 fils qui envoient chacun 2 500 paquets distincts, When la boucle de traitement les retire pendant les envois, Then 10 000 paquets sont retirés, chacun une seule fois, dans l'ordre de dépôt de son fil.
- AC6 [API] (R4): Given 1 000 trames valides analysées sur un fil, When un autre fil consomme la file de réception en même temps, Then il lit 1 000 paquets, chacun une seule fois, sans exception.
- AC7 [API] (R5): Given un communicateur série dont la boucle de traitement tourne avec une liaison simulée, When l'arrêt est demandé depuis un autre fil, Then la boucle se termine en moins de 1 s.
- AC8 [API] (R6): Given la trame intacte d'AC1, When elle est décodée avec le profil A5-02-05, Then `TMP` vaut 26,7 °C à 0,05 près.
- AC9 [API] (R6): Given le profil A5-02-05, `TMP` = 26,6667 et l'émetteur `01:81:B7:44`, When la trame est construite, Then ses octets sont `55 00 0A 07 01 EB A5 00 00 55 08 01 81 B7 44 00 03 FF FF FF FF FF 00 5C`.
- AC10 [API] (R6): Given un communicateur sans callback qui a lu le Base ID `FF:87:CA:00` dans la réponse du module, When il reçoit la demande d'apprentissage UTE `55 00 0D 07 01 FD D4 A0 01 46 00 00 05 D2 05 91 62 C6 00 00 FF FF FF FF 30 00 6C`, Then 1 réponse d'émetteur `FF:87:CA:00` vers `05:91:62:C6` est mise en file d'envoi.
- AC11 [E2E] (NFR1): Given la solution livrée, When on lit le framework cible de chacun des 3 projets, Then les 3 ciblent `net10.0`.
- AC12 [E2E] (NFR2): Given la solution restaurée, When on liste les paquets vulnérables, transitifs inclus, Then 0 paquet est listé.
## Cas limites et erreurs
- AC1 — trame reçue avec une somme de contrôle invalide, suivie d'une trame intacte (UC1-A1)
- AC2 — lancement depuis un répertoire vide, sans catalogue des profils (UC2-A1)
- AC3 — catalogue des profils tronqué : erreur explicite, sans résultat de décodage (UC2-E1)
- AC4 — découverte de profils demandée à un paquet créé après un premier
- AC5 — envois simultanés pendant le retrait des paquets (UC4-A1)
- AC6 — consommation de la file de réception pendant l'analyse (UC1-A2)
- AC7 — arrêt demandé depuis un autre fil pendant le traitement
## Hors périmètre
- Nouvelle interface publique pour de nouveaux usages et nouvelle interface utilisateur.
- Nouveaux profils EnOcean.
- Essai sur matériel.
- Écarts moyens et mineurs sans lien avec les 4 bugs graves (ils restent listés).
- Licence : vérification puis ajout de la licence MIT avec la notice d'origine, dans une tâche séparée.
## Dépendances, risques et notes techniques
- Ordre de livraison, en plusieurs PR courtes : filet de tests et contrôle qualité réussi, passage à .NET 10 LTS et mise à jour des dépendances, correction des 4 bugs (chacun avec un test en échec avant correction), puis refactoring limité au code touché.
- Un bug non reproductible par un test est écarté avec une justification écrite ; les critères d'acceptation associés restent exigés.
- Non-régression prouvée par tests automatisés seuls, sans matériel : les valeurs décodées, les octets des trames et la réponse d'apprentissage restent ceux de la bibliothèque Python de référence.
- Exigences non fonctionnelles sans critère dédié : paquets Microsoft en 10.x et autres en dernière version stable ; contrôle qualité réussi avec 0 avertissement ; 100 % des tests réussis (les 39 actuels et les nouveaux).
- L'interface publique peut changer (seul utilisateur : le propriétaire).
- Une longueur de trame elle-même corrompue peut encore retarder ou faire perdre les trames suivantes (comportement de la référence).
- Un catalogue des profils différent placé dans le répertoire de lancement n'est plus pris en compte.
- Bibliothèque sans interface web : les mentions [API] et [E2E] désignent son interface publique et la solution entière.
- Échéance de la première tranche : 31/03/2027.
## Vérification par l'agent test
| # | Critère | Scénario (GWT) | Statut | Preuve / commentaire |
|---|---|---|---|---|
| AC1 | Trame corrompue rejetée, réception poursuivie | Given une trame altérée puis la même intacte → Then fin en moins de 1 s, exactement 1 paquet reçu | ✅ | `Enocean.Test/CommunicatorTest.cs::[AC1] AC1_UC1_A1_Parse_CorruptedThenIntactFrame_DeliversOnlyTheIntactPacket`; `Enocean.Test/CommunicatorTest.cs::[AC1] AC1_U… |
| AC2 | Décodage depuis un répertoire vide | Given un lancement sans `EEP.xml` → Then `TMP` a la valeur brute 85 | ✅ | `Enocean.Test/EepCatalogTest.cs::[AC2] AC2_UC2_ParseEep_FromEmptyDirectory_ReturnsRawTemperature` |
| AC3 | Catalogue illisible signalé | Given un catalogue tronqué → Then erreur nommant `EEP.xml`, sans résultat | ✅ | `Enocean.Test/EepCatalogTest.cs::[AC3] UC2_E1_ParseEep_TruncatedCatalogue_ThrowsNamingEepXml` |
| AC4 | Découverte sur un second paquet | Given un premier paquet déjà créé → Then `Switch Buttons  Push Button` | ✅ | `Enocean.Test/DiscoveryTest.cs::[AC4] AC4_UC3_DiscoverFromRorg_SecondPacketKnownProfile_ReturnsFuncAndTypeDescriptions` |
| AC5 | Envois simultanés sans perte ni doublon | Given 4 fils de 2 500 paquets → Then 10 000 paquets retirés une fois, en ordre | ✅ | `Enocean.Test/CommunicatorConcurrencyTest.cs::[AC5] AC5_UC4_A1_Send_FromFourThreadsWhileRunning_WritesEachPacketOnceInSenderOrder` |
| AC6 | Réception simultanée sans perte ni doublon | Given 1 000 trames analysées → Then 1 000 paquets lus une fois, sans exception | ✅ | `Enocean.Test/CommunicatorConcurrencyTest.cs::[AC6] AC6_UC1_A2_Parse_WhileAnotherThreadConsumes_DeliversEachPacketOnce` |
| AC7 | Arrêt effectif de la boucle de traitement | Given une boucle en cours → Then fin en moins de 1 s après l'arrêt | ✅ | `Enocean.Test/SerialCommunicatorTest.cs::[AC7] AC7_Stop_WhileRunning_RunEndsWithinOneSecond` |
| AC8 | Température décodée inchangée | Given la trame intacte, profil A5-02-05 → Then `TMP` vaut 26,7 °C à 0,05 près | ✅ | `Enocean.Test/ReferenceBehaviourTest.cs::[AC8] AC8_ParseEep_ReferenceFrameWithA50205_ReturnsTemperature` |
| AC9 | Trame construite inchangée | Given `TMP` = 26,6667 → Then octets identiques à ceux de l'AC9 | ✅ | `Enocean.Test/ReferenceBehaviourTest.cs::[AC9] AC9_Create_A50205Temperature_BuildsReferenceBytes` |
| AC10 | Réponse d'apprentissage UTE | Given une demande UTE → Then 1 réponse mise en file d'envoi | ✅ | `Enocean.Test/ReferenceBehaviourTest.cs::[AC10] AC10_Parse_UteTeachInAfterBaseIdRead_QueuesOneResponse` |
| AC11 | Socle .NET 10 pour les 3 projets | Given la solution livrée → Then les 3 projets ciblent `net10.0` | ✅ | `Enocean.Test/SolutionBaselineTest.cs::[AC11] AC11_Project_TargetsNet10` (3 projets) |
| AC12 | Aucune dépendance vulnérable | Given la solution restaurée → Then 0 paquet vulnérable listé | ✅ | `Enocean.Test/SolutionBaselineTest.cs::[AC12] AC12_RestoredSolution_HasNoVulnerablePackage` |

Synthèse : 12/12 validés — Cas limites : 7/7 — Anomalies : aucune — Verdict : PRÊT À CLÔTURER
## Definition of Done
- [ ] Chaque critère d'acceptation prouvé par un test automatisé vert (tableau de vérification : PRÊT À CLÔTURER)
- [ ] Quality gate verte, revues sans finding Critical ou Major ouvert
- [ ] Recette product owner ACCEPT
- [ ] Documentation et règles métier à jour
## Liens
- Spec : docs/specs/SPEC-001-refactoring-fiabilite-dependances.md
- Cas d'utilisation : docs/usecases/SPEC-001-refactoring-fiabilite-dependances.md
- Item de backlog : docs/backlog/SPEC-001-refactoring-fiabilite-dependances.md
- Règles métier : docs/domains/communication-radio/regles-metier.md
- Règles métier : docs/domains/profils-equipements/regles-metier.md
## Métadonnées
- Type: feature
- Priorité: H
- Parent: aucun
- Labels: communication-radio, profils-equipements
- Composant: API
- Source: SPEC-001
- Refinement: 2026-12-22 — testabilité 12/12 (dotnet-test-engineer)

# Obtenir le Base ID, épargner le processeur et construire sous Linux
## Contexte
Le propriétaire de la bibliothèque EnOcean, seul utilisateur à ce jour, ne peut pas la laisser tourner sans occuper le poste, obtenir de façon fiable le Base ID (l'adresse de base du module radio) ni construire la solution sous Linux. Ce ticket livre la première tranche des écarts moyens restés après la fiabilisation : M1 (repos), M3 (Base ID) et M8 (construction sous Linux).
## User story
En tant que propriétaire de la bibliothèque, je veux la laisser tourner au repos, obtenir le Base ID sans blocage et la construire sous Linux, afin de fermer 3 écarts sur 3 (M1, M3, M8), chacun prouvé par un contrôle en échec avant correction, au plus tard le 2027-06-30.
## Critères d'acceptation
- AC13 [API] (R1): Given une boucle de traitement démarrée sur une liaison simulée, file d'envoi vide, When 5 s s'écoulent sans dépôt, Then la boucle a consommé moins de 250 ms de temps processeur.
- AC14 [API] (R1): Given une boucle de traitement au repos depuis 1 s, When un paquet est déposé, Then sa trame est écrite sur la liaison en moins de 100 ms.
- AC16 [API] (R2): Given un communicateur avec callback, sans Base ID connu, boucle active, When le Base ID est demandé, le module répondant `FF:87:CA:00`, Then la demande rend `FF:87:CA:00` au plus 1 s après la réponse, le callback ayant reçu cette réponse une fois.
- AC18 [API] (R2): Given un module silencieux, sans Base ID connu, When le Base ID est demandé, Then l'appelant reprend la main en moins de 100 ms, la demande restant en cours.
- AC19 [API] (R2): Given un module qui n'envoie rien, ou seulement une réponse en erreur, When le Base ID est demandé, Then la demande se termine sans Base ID entre 10 s et 10,5 s, sans exception.
- AC20 [API] (R2): Given une demande du Base ID en cours depuis 200 ms, module silencieux, When l'arrêt est demandé, Then la demande se termine sans Base ID en moins de 200 ms.
- AC21 [API] (R3): Given une demande terminée sans Base ID, dont la réponse `FF:80:00:01` est arrivée ensuite, When une seconde demande reçoit la réponse `FF:87:CA:00`, Then le module a reçu 2 demandes, la seconde rendant `FF:87:CA:00`.
- AC22 [API] (R3): Given un Base ID `FF:87:CA:00` déjà obtenu, When il est demandé à nouveau, Then il est rendu en moins de 100 ms, sans nouvelle demande au module.
- AC23 [API] (R4): Given un communicateur sans callback dont la file de réception contient les trames radio A, B, When le Base ID est demandé, le module envoyant une trame radio C puis la réponse, Then la file rend A, B, C, réponse dans cet ordre, chacun une seule fois.
- AC24 [E2E] (NFR1): Given un clone neuf du dépôt sous Linux avec le SDK .NET 10, When la construction automatisée restaure puis construit `enocean.api.sln`, Then elle se termine avec 0 erreur.
- AC25 [API] (R5): Given un communicateur avec callback, apprentissage non activé explicitement, Base ID `FF:87:CA:00` connu, When il reçoit une demande d'apprentissage UTE, Then aucune réponse n'est mise en file d'envoi, le callback ayant reçu la demande une fois.
- AC26 [API] (R5): Given un communicateur avec callback, apprentissage activé explicitement, Base ID `FF:87:CA:00` connu, When il reçoit une demande d'apprentissage UTE de `05:91:62:C6`, Then 1 réponse d'émetteur `FF:87:CA:00` vers `05:91:62:C6` est mise en file d'envoi.
## Cas limites et erreurs
- AC19 — module silencieux ou réponse en erreur : la demande du Base ID se termine sans Base ID et sans exception (UC9-E1, UC9-E2)
- AC20 — arrêt demandé pendant une demande en cours : elle se termine sans Base ID (UC9-E3)
- AC21 — réponse arrivée après la fin d'une demande : elle est ignorée et une nouvelle demande est envoyée
- AC25 — apprentissage UTE non activé explicitement : aucune réponse, la demande est remise au callback (UC10-E1)
## Hors périmètre
- Les écarts M2, M4, M5, M6 et M7, prévus pour la tranche suivante.
- Les bugs graves H1 à H4 et la mise à niveau du socle, traités par SPEC-001.
- Les écarts moyens M9 et M10 et les écarts mineurs I1 à I9.
- Tout écart, ou partie d'écart, déjà corrigé par SPEC-001.
- Nouveaux usages, nouvelle interface utilisateur, nouveaux profils EnOcean.
- Essai sur matériel.
## Dépendances, risques et notes techniques
- Changement de comportement : avec un callback, la réponse à un apprentissage UTE exige désormais une activation explicite ; un utilisateur qui comptait sur la valeur par défaut doit l'activer. Sans callback, rien ne change.
- L'interface publique de lecture du Base ID peut changer ; les tests et le démonstrateur peuvent être adaptés sans changer les valeurs vérifiées.
- Non-régression : valeurs décodées, trames construites, ordre de traitement, arrêt et construction sous Windows inchangés ; quality gate avec 0 avertissement et 100 % des tests réussis, sans matériel.
- La preuve de AC24 demande une construction automatisée exécutée sous Linux ; le dépôt n'a pas de CI aujourd'hui.
- Acteurs externes : module EnOcean sur port série (simulé dans les tests).
- AC24 [E2E] désigne la solution entière : la bibliothèque n'a pas d'interface web.
- Les bornes de temps de AC13, AC16, AC18, AC19, AC20 et AC22 sont des bornes de test non validées par le demandeur.
- Critères manquants relevés par les cas d'utilisation : Base ID rendu sans callback, demandes simultanées, demande depuis le callback, réponse de succès sans 4 octets, demande sans boucle active, Base ID inconnu lors d'un apprentissage.
- AC19 et AC21 demandent une horloge simulée, minuteries comprises, accessible depuis la demande du Base ID : une borne de 10 s en temps réel ne serait pas fiable.
- La preuve de AC24 demande que la branche soit poussée sur GitHub, avec un job ou une étape nommé d'après AC24.
## Vérification par l'agent test
| # | Critère | Scénario (GWT) | Statut | Preuve / commentaire |
|---|---|---|---|---|
| AC13 | Processeur épargné au repos | Given file vide When 5 s → Then moins de 250 ms de processeur | ✅ | `Enocean.Test/SerialCommunicatorTest.cs::[AC13] AC13_Run_EmptySendQueueForFiveSeconds_UsesLessThan250MillisecondsOfProcessorTime` |
| AC14 | Envoi sans délai après repos | Given repos 1 s When dépôt → Then trame écrite en moins de 100 ms | ✅ | `Enocean.Test/SerialCommunicatorTest.cs::[AC14] AC14_Run_PacketDepositedAfterOneSecondAtRest_IsWrittenWithin100Milliseconds` (2 cas) |
| AC16 | Base ID obtenu avec callback | Given callback When demande → Then Base ID au plus 1 s après réponse | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC16] AC16_UC9_RequestBaseIdAsync_WithCallbackAndRunningLoop_ReturnsTheModuleBaseId` |
| AC18 | Appelant non bloqué | Given module silencieux When demande → Then main rendue en moins de 100 ms | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC18] AC18_UC9_RequestBaseIdAsync_SilentModule_ReturnsAtOnceAndStaysPending` |
| AC19 | Fin sans Base ID après 10 s | Given aucune réponse valide When demande → Then fin entre 10 s et 10,5 s | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC19] AC19_UC9_E1_RequestBaseIdAsync_SilentModule_EndsWithoutBaseIdAtTenSeconds`; `Enocean.Test/BaseIdRequestTest.cs::[AC1… |
| AC20 | Arrêt pendant une demande | Given demande en cours When arrêt → Then fin en moins de 200 ms | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC20] AC20_UC9_E3_Stop_WithAPendingRequest_EndsItWithoutBaseId` |
| AC21 | Réponse tardive ignorée | Given une demande terminée sans Base ID, dont la réponse `F…→ le module a reçu 2 demandes, la seconde rendant `FF:87:CA:00`. | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC21] AC21_UC9_A3_RequestBaseIdAsync_AfterALateResponse_AsksAgainAndGivesTheNewBaseId` |
| AC22 | Base ID connu réutilisé | Given Base ID connu When demande → Then rendu en moins de 100 ms | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC22] AC22_UC9_A1_RequestBaseIdAsync_BaseIdAlreadyObtained_SendsNoNewRequest` |
| AC23 | Ordre de la file préservé | Given trames A, B When demande → Then A, B, C, réponse, une fois chacun | ✅ | `Enocean.Test/BaseIdRequestTest.cs::[AC23] AC23_UC9_A2_RequestBaseIdAsync_WithoutCallback_KeepsEveryPacketInOrder` |
| AC24 | Construction sous Linux | Given clone neuf sous Linux When construction → Then 0 erreur | ✅ | `.github/workflows/build.yml::[AC24] AC24 - restaure et construit enocean.api.sln sous Linux` (GitHub Actions, commit 6fe2b7b, 0 erreur, 0 avertissement : http… |
| AC25 | Pas de réponse UTE sans activation | Given non activé When demande UTE → Then aucune réponse | ✅ | `Enocean.Test/TeachInTest.cs::[AC25] AC25_UC10_E1_CallbackWithoutExplicitTeachIn_QueuesNoResponse`; `Enocean.Test/TeachInTest.cs::[AC25] AC25_UC10_E1_SerialCom… |
| AC26 | Réponse UTE après activation | Given activé When demande UTE → Then 1 réponse en file d'envoi | ✅ | `Enocean.Test/TeachInTest.cs::[AC26] AC26_UC10_CallbackWithExplicitTeachIn_QueuesOneResponseToTheSender` (2 cas) |

Synthèse : 12/12 validés — Cas limites : 4/4 — Anomalies : aucune — Verdict : PRÊT À CLÔTURER
## Definition of Done
- [ ] Chaque critère d'acceptation prouvé par un test automatisé vert (tableau de vérification : PRÊT À CLÔTURER)
- [ ] Quality gate verte, revues sans finding Critical ou Major ouvert
- [ ] Recette product owner ACCEPT
- [ ] Documentation et règles métier à jour
## Liens
- Spec : docs/specs/SPEC-002-corriger-ecarts-moyens.md
- Cas d'utilisation : docs/usecases/SPEC-002-corriger-ecarts-moyens.md
- Item de backlog : docs/backlog/SPEC-002-corriger-ecarts-moyens.md
- Règles métier : docs/domains/communication-radio/regles-metier.md
## Métadonnées
- Type: feature
- Priorité: M
- Parent: aucun
- Labels: communication-radio
- Composant: API+WEB
- Source: SPEC-002
- Refinement: 2026-12-23 — testabilité 12/12 (dotnet-test-engineer)

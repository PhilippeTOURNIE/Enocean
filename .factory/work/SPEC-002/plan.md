# PLAN SPEC-002
Branch: feat/4-corriger-ecarts-moyens
Style: bibliothèque de protocole en couches techniques (inferred, aucun ADR) — rules applied: R1 à R7 de `.factory/arch-check.md`, surtout R4 (`Communicator` = frontière entre fils) et R6 (pas de nouvel état public) | Versions: net10.0 (C# 14), EF sans objet, Angular sans objet | Prior art: back `Enocean.Core/Communicators/SerialCommunicator.cs` (horloge `TimeProvider` interne) et `Enocean.Test/SimulatedSerialCommunicator.cs`, front aucun
Design: tout reste dans les 3 projets existants ; ni DDD, ni DI, ni nouvelle couche. Aucun ADR (choix réversibles, un seul utilisateur).
Repos (M1) : `Run` reste synchrone et attend un signal (`Monitor` privé) émis par `Send` et `Stop`, avec un réveil de secours toutes les 25 ms, car `Transmit` est public et `Transmit.Enqueue` contourne `Send`. Écarté : `Channel<Packet>` (casse l'API publique et ses tests) ; masquer `Transmit` relève de M5, hors périmètre.
Base ID (M3) : une seule demande en cours, partagée par les appelants simultanés ; réponse captée dans `Deliver` avant la remise au callback ou à la file, donc sans retirer ni réordonner de paquet. Le résultat est donné avant l'appel du callback : un callback lent ou en erreur ne fait pas perdre le Base ID. Aucun callback ni événement n'est appelé sous verrou. Écarté : relire la file de réception, cause de M3.
Apprentissage (R5) : un seul état, l'interrupteur `TeachIn` existant ; non renseigné, il vaut actif sans callback et inactif avec callback. Écarté : un second indicateur « activé explicitement », qui laisserait `TeachIn` afficher « actif » sans que la bibliothèque réponde.
Preuves : tests en échec d'abord ; chaque écart (M1, M3, M8) ajoute sa ligne rouge puis verte à `.factory/work/SPEC-002/bugs-evidence.md` (fichier de suivi, hors `files:`). L'ID d'AC ou de scénario est dans le nom de la méthode, jamais dans `[TestMethod("…")]`. Avant de rendre chaque tâche : `fx run lint --no-incremental` (0 avertissement), car le lint de la gate est incrémental.
assumed: le getter `BaseId` rend la valeur connue ou `null`, sans rien envoyer ni attendre ; `RequestBaseIdAsync()` porte seule la demande, le setter ne change pas.
assumed: un appel fait pendant une demande en cours s'y rattache (1 seule commande au module) et se termine avec elle, donc 10 s au plus après la première demande.
assumed: après un arrêt, la demande se termine tout de suite sans Base ID, sa commande restant en file d'envoi (A5).
assumed: avec un callback et sans réglage de l'utilisateur, `TeachIn` se lit désormais `false` ; le comportement est celui de R5 et A16.
Complexity: `Microsoft.Extensions.TimeProvider.Testing` 10.11.1 (MIT, `Enocean.Test` seulement) — needed because AC19 et AC21 exigent une horloge simulée avec minuteries | simpler alternative rejected because compléter `ManualClock` revient à réécrire et maintenir des minuteries simulées
Complexity: réveil de secours de 25 ms — needed because un dépôt par `Transmit.Enqueue` n'émet aucun signal | simpler alternative rejected because une pause fixe seule retarderait aussi chaque `Send`
Complexity: `.github/workflows/build.yml` — needed because AC24 et A10 exigent une construction automatisée sous Linux | simpler alternative rejected because le contrôle de casse local seul a été écarté par Q4
Contract: aucune route HTTP ; API publique → `Task<List<byte>?> Communicator.RequestBaseIdAsync()` (nouveau) : 4 octets, ou `null` sans Base ID ; `BaseId { get; set; }` sans effet de bord ; `Communicator(Action<Packet>? callback = null, bool? teachIn = null)` | errors: silence, réponse en erreur ou de taille différente de 4 octets → `null` à 10 s ; arrêt → `null` aussitôt ; aucune exception | auth: none (réponse UTE avec callback seulement si `TeachIn` a été mis à `true`)
Risks: la preuve de AC24 dépend d'un push, soumis à l'accord de l'utilisateur (étape E1) → T1 et T2 restent deux commits distincts, jamais fusionnés, pour obtenir une exécution rouge puis verte ; sans accord, AC24 et la preuve de M8 restent ouverts
Risks: un appelant qui comptait sur le getter `BaseId` pour interroger le module compile toujours et reçoit `null` ; un callback sans `TeachIn` ne répond plus aux demandes UTE → README en T6 ; blast radius par recherche textuelle (Roslyn indisponible) : `Enocean.Test` seulement, le démonstrateur fixe déjà `BaseId` et `TeachIn`
Risks: AC13 et AC14 mesurent du temps réel → temps processeur du processus et non durée écoulée, tests déjà séquentiels (`DoNotParallelize`), instant d'écriture relevé dans `WriteFrame`
Risks: T4 seule laisse une demande sans réponse en attente sans fin → T5 la suit immédiatement ; ne pas livrer T4 sans T5
Cas d'utilisation: docs/usecases/SPEC-002-corriger-ecarts-moyens.md — UC 4/4, exceptions 6/6 livrées et testées — sans tâche: none
## T1 — Construire la solution sous Linux dans GitHub Actions
files: .github/workflows/build.yml (new)
do: `on: push` (toutes branches), `permissions: contents: read`, job `build-linux` sur `ubuntu-latest`, `timeout-minutes: 10`, `actions/checkout@v7`, `actions/setup-dotnet@v6` avec `dotnet-version: 10.0.x` et, sur cette étape, `DOTNET_INSTALL_DIR: ${{ runner.temp }}/dotnet` pour écarter les SDK préinstallés ; une étape échoue si `dotnet --version` ne commence pas par `10.`.
do: étape nommée `AC24 - restaure et construit enocean.api.sln sous Linux` : `dotnet restore enocean.api.sln`, puis `dotnet build enocean.api.sln --no-restore` ; ni `continue-on-error`, ni secret, ni publication.
do: ne corriger aucun chemin (T2) et ne rien pousser (E1). Si Docker répond, exécuter ces deux commandes dans `mcr.microsoft.com/dotnet/sdk:10.0` sur une copie des seuls fichiers suivis, hors du dépôt, et noter l'échec attendu (projet `Enocean.core` introuvable) dans `bugs-evidence.md`.
covers: AC24
uc: UC11
test: e2e .github/workflows/build.yml (`UC11-nominal`, étape AC24, rouge avant T2, prouvée en E1) ; non-régression Windows — `fx run build`
deps: none   parallel: no   agent: factory:dotnet-engineer
## T2 — M8 : écrire les chemins de projet à la casse exacte
files: enocean.api.sln (mod), Enocean.Console/Enocean.Console.csproj (mod), Enocean.Test/Enocean.Test.csproj (mod), Enocean.Test/SolutionBaselineTest.cs (mod), CLAUDE.md (mod)
do: test rouge d'abord : `UC11_ProjectPaths_MatchTheCaseOnDisk` lit les chemins `.csproj` de la solution et les `ProjectReference` des 4 projets, puis compare chaque segment aux noms réels du disque en `StringComparison.Ordinal` ; il échoue aussi si aucun chemin n'est trouvé.
do: `Enocean.core\` → `Enocean.Core\` aux 3 emplacements, rien d'autre ; refaire `fx run install`, puis le contrôle Docker de T1 sur une copie contenant ces corrections non committées, attendu à 0 erreur.
do: `CLAUDE.md` : retirer la ligne de convention sur la casse des chemins ; mentionner la construction Linux (`.github/workflows/build.yml`) dans « Stack ».
covers: AC24
uc: UC11
test: unit Enocean.Test/SolutionBaselineTest.cs (`UC11_…` casse des chemins, contrôle local de `UC11-nominal`) — `fx run test-one --filter "FullyQualifiedName~SolutionBaselineTest"`, puis `fx run test`
deps: T1   parallel: no   agent: factory:dotnet-engineer
## T3 — M1 : attendre un paquet sans occuper le processeur
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Core/Communicators/SerialCommunicator.cs (mod), Enocean.Test/SerialCommunicatorTest.cs (mod), Enocean.Test/SimulatedSerialCommunicator.cs (mod)
do: tests rouges d'abord : AC13, écart de `Environment.CpuUsage.TotalTime` sur 5 s réelles, boucle démarrée et liaison simulée ; AC14, repos de 1 s puis dépôt, instant relevé par `Stopwatch.GetTimestamp()` dans `WriteFrame` du simulateur, deux cas : `Send` et `Transmit.Enqueue`.
do: `Communicator` : `private protected void WaitForPacket()` attend sous un verrou privé (`Monitor.Wait`, 25 ms au plus) si `_Transmit` est vide et `StopFlag` faux, conditions relues sous le verrou ; `Send` et `Stop` font `Monitor.PulseAll` après le dépôt ou la pose de l'arrêt, sans appeler de code utilisateur sous le verrou.
do: `Run` appelle `WaitForPacket()` quand `GetFromSendQueue()` rend `null` ; ordre d'envoi, arrêt, erreur d'envoi et fermeture du port inchangés.
covers: AC13, AC14
uc: UC8
test: unit Enocean.Test/SerialCommunicatorTest.cs (`AC13_…`, `AC14_…` ; `UC8_Stop_AtRest_…` arrêt au repos en moins de 1 s) — `fx run test-one --filter "FullyQualifiedName~SerialCommunicatorTest|FullyQualifiedName~CommunicatorConcurrencyTest"`
deps: T2   parallel: no   agent: factory:dotnet-engineer
## T4 — M3 : demander le Base ID sans bloquer, avec ou sans callback
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Test/BaseIdRequestTest.cs (mod), Enocean.Test/CommunicatorTest.cs (mod), Enocean.Test/ReferenceBehaviourTest.cs (mod)
do: preuve rouge d'abord : `RequestBaseIdAsync()` provisoire qui rend `Task.FromResult(BaseId)` avec l'ancien getter ; noter l'échec de AC16, AC18 et AC23 dans `bugs-evidence.md`, puis remplacer.
do: `RequestBaseIdAsync()` : sous un verrou dédié, rendre le Base ID connu ou la demande en cours, sinon enregistrer un `TaskCompletionSource<List<byte>?>` (`RunContinuationsAsynchronously`) ; déposer ensuite, hors verrou, une seule commande `0x08` par `Send`. `Deliver` commence par capter une `ResponsePacket` de succès à 4 octets si une demande est en cours (`_BaseId`, puis fin de la demande), puis remet le paquet comme aujourd'hui. Le getter `BaseId` devient une simple lecture ; boucle et `Thread.Sleep` supprimés.
do: adapter les tests existants (`BaseId_ResponseAlreadyInTheQueue_…`, `CommunicatorTest.BaseId`, AC10 de SPEC-001) sans changer de valeur vérifiée ; `SimulatedModule` répond sans fil dédié ni attente.
covers: AC16, AC18, AC22, AC23
uc: UC9, UC9-A1, UC9-A2, UC9-A4, UC9-A5
test: unit Enocean.Test/BaseIdRequestTest.cs (`AC16_…` avec `SimulatedSerialCommunicator` et boucle active, callback appelé 1 fois ; `AC18_…` ; `AC22_…` 0 commande ; `AC23_UC9_A2_…` file A, B, C, réponse, et Base ID rendu sans callback ; `UC9_A4_…` deux appels simultanés, même valeur ; `UC9_A5_…` demande faite dans le callback, qui rend la main, puis aboutit) — `fx run test-one --filter "FullyQualifiedName~BaseIdRequestTest|FullyQualifiedName~CommunicatorTest|FullyQualifiedName~ReferenceBehaviourTest"`
deps: T3   parallel: no   agent: factory:dotnet-engineer
## T5 — M3 : terminer la demande sans Base ID à 10 s ou à l'arrêt
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Core/Communicators/SerialCommunicator.cs (mod), Enocean.Test/Enocean.Test.csproj (mod), Enocean.Test/BaseIdRequestTest.cs (mod), docs/glossary.md (mod)
do: remonter `internal TimeProvider TimeProvider { get; init; }` de `SerialCommunicator` à `Communicator`, sans changer les tests d'horloge existants ; ajouter `Microsoft.Extensions.TimeProvider.Testing` 10.11.1 à `Enocean.Test` (jamais 11.x), puis `fx run install`.
do: `internal static readonly TimeSpan BaseIdTimeout` = 10 s, minuterie `TimeProvider.CreateTimer` à un seul déclenchement. Une seule méthode privée termine une demande (réponse, délai ou arrêt) : le premier la retire sous verrou et libère la minuterie, les suivants sont sans effet. `Stop()` la termine par `null` avant de lever `StopFlagEvent` ; `RequestBaseIdAsync` relit `StopFlag` après avoir déposé la commande.
do: `docs/glossary.md` : ajouter « Demande du Base ID » = `RequestBaseIdAsync`.
covers: AC19, AC20, AC21
uc: UC9, UC9-A3, UC9-E1, UC9-E2, UC9-E3, UC9-E4
test: unit Enocean.Test/BaseIdRequestTest.cs avec `FakeTimeProvider` (`AC19_UC9_E1_…` silence et `AC19_UC9_E2_…` réponse en erreur : en cours juste avant 10 s, `null` à 10 s ; `UC9_E2_…` succès à 3 puis 5 octets, même issue ; `AC20_UC9_E3_…` arrêt après 200 ms simulées, fin en moins de 200 ms réelles ; `AC21_UC9_A3_…` réponse tardive remise mais ignorée, 2 demandes écrites, second Base ID rendu ; `UC9_E4_…` sans boucle, commande encore en file et `null` à 10 s ; `UC9_E3_…` demande faite après l'arrêt) — `fx run test-one --filter "FullyQualifiedName~BaseIdRequestTest|FullyQualifiedName~InterByteTimeoutTest|FullyQualifiedName~ReceptionLogTest"`, puis `fx run test`
deps: T4   parallel: no   agent: factory:dotnet-engineer
## T6 — R5 : répondre à un apprentissage UTE avec un callback sur activation explicite
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Test/TeachInTest.cs (mod), Enocean.Test/ShortFrameTest.cs (mod), README.md (mod)
do: test AC25 rouge d'abord ; constructeur `bool? teachIn = null` et `_TeachIn = teachIn ?? callback is null` ; commentaires de `TeachIn` et du constructeur à jour ; `Deliver` et la réponse UTE inchangées.
do: `ShortFrameTest.Parse_AnyDataLengthOfAnyTypeAndRorg_…` crée un communicateur avec callback : y ajouter `TeachIn = true`, sinon la réponse UTE aux trames courtes n'est plus exercée ; aucune valeur vérifiée ne change.
do: `README.md` : `RequestBaseIdAsync()` (délai, arrêt, `null`), `BaseId` sans demande, ne pas attendre le résultat dans le callback (A4), `TeachIn = true` à fixer avec un callback.
covers: AC25, AC26
uc: UC10, UC10-E1, UC10-E2
test: unit Enocean.Test/TeachInTest.cs (`AC25_UC10_E1_…` 0 réponse, callback appelé 1 fois ; `AC26_UC10_…` activation à la création puis ensuite, 1 réponse `FF:87:CA:00` vers `05:91:62:C6` ; `UC10_E2_…` activé mais Base ID inconnu, 0 réponse) — `fx run test-one --filter "FullyQualifiedName~TeachInTest|FullyQualifiedName~ShortFrameTest|FullyQualifiedName~ReferenceBehaviourTest"`, puis `fx run test`, `fx run lint --no-incremental` et `fx run format-check`
deps: T5   parallel: no   agent: factory:dotnet-engineer
## E1 — Prouver AC24 sur GitHub (étape manuelle, accord de l'utilisateur requis avant tout push)
Quand : dès que T1 et T2 sont committées, ou plus tard, mais avant la recette. Ce n'est pas une tâche d'agent : l'orchestrateur demande l'accord, puis exécute.
1. Rouge : `git push origin <commit T1>:refs/heads/feat/4-corriger-ecarts-moyens`, attendre la fin de l'exécution (`gh run list --commit <commit T1>`) ; l'étape AC24 doit échouer sur le projet `Enocean.core` introuvable, et non pour une autre cause.
2. Vert : `git push -u origin feat/4-corriger-ecarts-moyens` ; l'étape AC24 réussit avec 0 erreur sur la tête de branche. Avance rapide seulement, jamais de push forcé.
3. Noter les deux URL d'exécution dans `bugs-evidence.md` (M8) et dans la preuve de AC24 ; la recette s'appuie sur l'exécution de la dernière tête poussée.

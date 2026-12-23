# PLAN SPEC-001
Branch: feat/1-refactoring-fiabilite-dependances
Style: bibliothèque de protocole en couches techniques (inferred, aucun ADR) — rules applied: R1 à R7 de `.factory/arch-check.md`, sens `Communicators → Packets → EEps → racine` | Versions: net8 → net10 (C# 14), EF sans objet, Angular sans objet | Prior art: back `Enocean.Test/CommunicatorTest.cs` (trames en octets littéraux), front aucun
Design: bibliothèque sans invariant multi-entités, donc ni DDD, ni DI, ni nouvelle couche ; tout reste dans les 3 projets existants. Aucun ADR (choix réversibles). `.factory/commands.env` reste inchangé : aucune nouvelle approbation de l'utilisateur n'est requise.
Lots (une PR chacun, dans l'ordre choisi) : lot 1 filet et gate = T1 à T3 ; lot 2 socle = T4, T5 ; lot 3 H1 à H3 = T6 à T8 ; lot 4 H4 et refactoring = T9, T10.
Catalogue : un seul `EepCatalog` immuable (`Lazy<T>`), ressource embarquée, partagé par décodage et découverte. Créer un `Packet` ne le charge pas ; décoder, découvrir ou construire lève l'erreur. Écarté : chemin `AppContext.BaseDirectory`, car le fichier peut encore manquer ou être remplacé (A1).
Files : `ConcurrentQueue<Packet>` et arrêt par `Interlocked`. Écarté : `Channel<Packet>`, car il impose une boucle asynchrone et casse les tests qui lisent `Transmit.Count` et `Receive.Count()`.
Preuve des bugs : T3 et T6 à T9 ajoutent chacune leur ligne à `.factory/work/SPEC-001/bugs-evidence.md` (rouge avant, vert après, ou écart justifié selon A10) ; ce fichier de suivi ne compte pas dans `files:`. Chaque test porte son AC ou son scénario dans son nom de méthode (`AC1_…`, `UC2_E1_…`), jamais dans `[TestMethod("…")]`, ignoré par MSTest 4.
assumed: MSTEST0037 (`Assert.IsTrue(a == b)`, environ 190 usages) est ramenée de warning à suggestion, son niveau en MSTest 3, pour ne pas réécrire le filet de tests pendant la montée de version ; les autres avertissements sont corrigés.
assumed: M1 (boucle sans pause), M3 et M8 (casse `Enocean.core\`) restent listés sans correction, car aucune règle R1 à R6 ne les exige (Out, A6) ; de M2, seule la relecture d'une trame après une exception du callback est corrigée (R4).
assumed: la découverte d'un type inconnu dans une func connue garde son texte actuel (description de la func seule) ; « aucun résultat » vaut pour un RORG ou une func inconnus.
assumed: pas de `global.json` ; le SDK 10 comme le SDK 11 compilent `net10.0`.
Complexity: `EepCatalog` — needed because H2 et H3 viennent de deux copies du catalogue | simpler alternative rejected because corriger le seul cache statique laisse le chemin relatif et l'échec avalé
Complexity: `InternalsVisibleTo("Enocean.Test")` — needed because AC3 exige d'injecter un catalogue tronqué | simpler alternative rejected because un constructeur public ouvrirait un usage nouveau (Out)
Complexity: 3 membres `protected` dans `SerialCommunicator` — needed because AC7 exige une liaison simulée | simpler alternative rejected because une interface de liaison ajouterait 2 types pour le même besoin
Complexity: T1 touche 10 fichiers (limite 5) — needed because `fx gate` reste rouge tant que format et nullabilité ne sont pas corrigés ensemble, et une gate rouge bloque le build | simpler alternative rejected because deux tâches laisseraient la première rouge
Contract: aucune route HTTP ; API publique → `EEP.Telegrams` et `EEP.InitOk` supprimés, `Communicator.Transmit`/`Receive` → `ConcurrentQueue<Packet>` | errors: catalogue illisible → `InvalidDataException` nommant `EEP.xml` ; somme de contrôle invalide → trame rejetée, sans exception ; profil inconnu → `null` ou résultat vide, comme aujourd'hui | auth: none
Risks: plusieurs PR contre l'outillage : `/factory:build` enchaîne T1 à T10 sur une branche et `/factory:ship` refuse un `status.md` incomplet → un commit par tâche permet d'ouvrir une PR par lot depuis le dernier commit du lot ; le mode d'ouverture est à décider avec l'utilisateur avant le build
Risks: MSTest 4 et .NET 10 (analyseurs en warning, `[Timeout(100)]` sensibles au démarrage à froid) → T4 et T5 séparées, filet T2 et T3 déjà vert, `new EEP()` des `ClassInitialize` précharge toujours le catalogue
Risks: H4 est une course, son test peut passer avant correction, et la partie « arrêt » paraît déjà correcte à la lecture → 10 exécutions avant correction, résultat noté dans `bugs-evidence.md`, écart justifié si rien n'échoue (A10) ; AC5 à AC7 restent exigés (A11)
Risks: blast radius : `Enocean.Core` et `Enocean.Test` changent avec l'API publique, `Enocean.Console` est recompilé ; recherche textuelle seulement, Roslyn indisponible → le lint de toute la solution à chaque tâche révèle tout appelant oublié
Cas d'utilisation: docs/usecases/SPEC-001-refactoring-fiabilite-dependances.md — UC 7/7, exceptions 7/7 livrées et testées — sans tâche: none
## T1 — Rendre le contrôle qualité vert
files: Enocean.Core/EEps/EEP.cs (mod), Enocean.Core/EEps/EEPDiscover.cs (mod), Enocean.Console/Material.cs (mod), Enocean.Console/Program.cs (mod), Enocean.Test/CommunicatorTest.cs (mod), Enocean.Test/PacketTest.cs (mod), Enocean.Test/TeachInTest.cs (mod), Enocean.Test/TemperatureSensorTestcs.cs (mod), Enocean.Test/UtilTest.cs (mod), CLAUDE.md (mod)
do: corriger les 8 avertissements de nullabilité sans `#pragma` ni changement de valeur : `EEP.cs:400`, `EEPDiscover.cs:14,34`, `Material.cs:9,13,14` (initialiseurs), `Program.cs:18` (`Action<Packet>`), `CommunicatorTest.cs:118`.
do: lancer `fx run format` (espaces blancs seulement) ; aucune valeur vérifiée ne change (A4).
do: retirer de « Known red » de `CLAUDE.md` les lignes `format-check` et `lint`.
covers: enabler — NFR4, gate verte exigée par toutes les tâches suivantes
test: non-régression Enocean.Test (39 tests) — `fx run format-check`, `fx run lint`, `fx run test`
deps: none   parallel: no   agent: factory:dotnet-engineer
## T2 — Filet de tests : décodage, construction, UTE, découverte
files: Enocean.Test/ReferenceBehaviourTest.cs (new), Enocean.Test/DiscoveryTest.cs (new), Enocean.Test/IsolatedCore.cs (new)
do: `ReferenceBehaviourTest` : AC8, AC9, AC10 (vider d'abord de `Transmit` la requête CO_RD_IDBASE émise par `BaseId`, puis compter 1 réponse) et profil inconnu.
do: `IsolatedCore` charge `Enocean.Core.dll` dans un `AssemblyLoadContext` neuf, non collectible, donc avec des statiques vierges comme dans un nouveau processus ; appels par réflexion.
do: `DiscoveryTest` fige, pour le premier paquet d'un contexte isolé, le format des deux surcharges de `DiscoverFromRorg` (RPS) et `null` pour un RORG ou une func inconnus. Tous ces tests sont verts sans toucher au code de production.
covers: AC8, AC9, AC10
uc: UC2, UC2-E2, UC3, UC3-E1, UC4, UC5
test: unit Enocean.Test/ReferenceBehaviourTest.cs (`UC2_E2_…` profil inconnu sans résultat) et Enocean.Test/DiscoveryTest.cs (`UC3_E1_…` découverte sans résultat) — `fx run test-one --filter "FullyQualifiedName~ReferenceBehaviourTest|FullyQualifiedName~DiscoveryTest"`
deps: T1   parallel: no   agent: factory:dotnet-test-engineer
## T3 — Rendre SerialCommunicator testable et figer son arrêt
files: Enocean.Core/Communicators/SerialCommunicator.cs (mod), Enocean.Test/SimulatedSerialCommunicator.cs (new), Enocean.Test/SerialCommunicatorTest.cs (new)
do: extraire sans changer le comportement `protected virtual void WriteFrame(byte[] frame)`, `protected virtual byte[] ReadAvailable()` et `protected void HandleDataReceived()` (corps actuel de `_serialPort_DataReceived`, qui l'appelle).
do: `SimulatedSerialCommunicator` redéfinit les deux méthodes virtuelles : trames écrites en mémoire, `IOException` à la demande ; aucun port ouvert.
do: tester arrêt pendant et avant `Run`, trame écrite égale à `Build()`, erreurs d'écriture et de lecture ; noter dans `bugs-evidence.md` si l'arrêt (H4) échoue avant correction. S'il échoue, déplacer ce test dans T9 pour garder la gate verte.
covers: AC7
uc: UC1-E1, UC4, UC4-E2, UC6, UC6-A1
test: unit Enocean.Test/SerialCommunicatorTest.cs (AC7 fin en moins de 1 s ; `UC1_E1_…` erreur de port ; `UC4_E2_…` erreur d'envoi ; `UC6_A1_…` 0 paquet envoyé) — `fx run test-one --filter "FullyQualifiedName~SerialCommunicatorTest"`
deps: T1   parallel: no   agent: factory:dotnet-engineer
## T4 — Passer les 3 projets à net10.0 et assainir les paquets
files: Enocean.Core/Enocean.Core.csproj (mod), Enocean.Console/Enocean.Console.csproj (mod), Enocean.Test/Enocean.Test.csproj (mod), Enocean.Test/SolutionBaselineTest.cs (new), CLAUDE.md (mod)
do: `net10.0` partout ; Core : retirer `Newtonsoft.Json` et `Microsoft.Extensions.Logging` (inutilisés, A5), garder `Logging.Abstractions` et `System.IO.Ports` ; Console : `Logging` et `Logging.Console`. Dernière 10.x, 10.0.16 au 2026-12-22, jamais 11.x (NFR3). Puis `fx run install`, car lint et test utilisent `--no-restore`.
do: `SolutionBaselineTest` remonte jusqu'à `enocean.api.sln` : AC11 lit les 3 csproj ; AC12 lance `dotnet list … package --vulnerable --include-transitive --format json`, `Assert.Inconclusive` seulement si la source NuGet est injoignable.
do: mettre à jour « Stack » de `CLAUDE.md`.
covers: AC11, AC12
uc: UC7
test: e2e Enocean.Test/SolutionBaselineTest.cs (AC11 et AC12 rouges avant) — `fx run test-one --filter "FullyQualifiedName~SolutionBaselineTest"`, puis `fx run test`
deps: T2, T3   parallel: no   agent: factory:dotnet-engineer
## T5 — Monter l'outillage de test (MSTest 4 sous VSTest)
files: Enocean.Test/Enocean.Test.csproj (mod), Enocean.Test/.editorconfig (new), Enocean.Test/GlobalUsings.cs (mod), CLAUDE.md (mod)
do: dernières stables, au 2026-12-22 : `Microsoft.NET.Test.Sdk` 18.13.0, `MSTest.TestAdapter` et `MSTest.TestFramework` 4.5.3, `coverlet.collector` 10.1.1 ; rester sous VSTest (pas de MTP, `commands.env` inchangé) ; `fx run install`.
do: `[assembly: DoNotParallelize]` dans `GlobalUsings.cs` (MSTEST0001, exécution séquentielle comme aujourd'hui) ; `.editorconfig` limité à `dotnet_diagnostic.MSTEST0037.severity = suggestion`.
do: aucune valeur vérifiée ni durée de `[Timeout]` modifiée ; `CLAUDE.md` : MSTest 4.
covers: enabler — NFR3, NFR4, NFR5
test: non-régression Enocean.Test (tous les tests, même nombre avant et après) — `fx run test`, `fx run lint`, `fx run format-check`
deps: T4   parallel: no   agent: factory:dotnet-engineer
## T6 — H1 : rejeter une trame invalide sans bloquer la réception
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Test/CommunicatorTest.cs (mod), docs/glossary.md (mod)
do: tests rouges d'abord, sous `[Timeout(1000)]` : trame altérée (dernier octet `00`, puis en-tête `EB` → `00`) suivie de la trame intacte, 1 seul appel du callback ; un callback qui lève ne reçoit pas la même trame à l'analyse suivante (R4).
do: dans `Parse()`, affecter `_Buffer = buffer` juste après `ParseMsg`, quel que soit le statut (comme la référence Python) ; supprimer l'affectation de fin de boucle.
do: `docs/glossary.md` : remplacer l'exemple par les termes des 2 domaines (trame, somme de contrôle, Base ID, apprentissage UTE, profil EEP, catalogue des profils = `EepCatalog`).
covers: AC1
uc: UC1
test: unit Enocean.Test/CommunicatorTest.cs — `fx run test-one --filter "FullyQualifiedName~CommunicatorTest"`
deps: T5   parallel: no   agent: factory:dotnet-engineer
## T7 — H3 : un seul catalogue pour le décodage et la découverte
files: Enocean.Core/EEps/EepCatalog.cs (new), Enocean.Core/EEps/EEP.cs (mod), Enocean.Core/EEps/EEPDiscover.cs (mod), Enocean.Test/DiscoveryTest.cs (mod)
do: test rouge d'abord : AC4 sur un second paquet, plus la surcharge `DiscoverFromRorg(RORG)`, de même résultat que pour le premier.
do: `internal sealed class EepCatalog` : `static EepCatalog Load(Stream)`, `IReadOnlyList<Telegram> Telegrams`, `Profile? Find(RORG rorg, int func, int type)`, `static readonly Lazy<EepCatalog> Default`.
do: `EEP` et `EEPDiscover` n'utilisent que ce catalogue ; supprimer `telegrams`, `Telegrams` et `xml_telegrams`. Le chemin relatif et l'échec avalé restent jusqu'à T8 (H2, prouvé à part).
covers: AC4
uc: UC3
test: unit Enocean.Test/DiscoveryTest.cs — `fx run test-one --filter "FullyQualifiedName~DiscoveryTest"`
deps: T5   parallel: no   agent: factory:dotnet-engineer
## T8 — H2 : catalogue embarqué, erreur explicite s'il est illisible
files: Enocean.Core/Enocean.Core.csproj (mod), Enocean.Core/EEps/EepCatalog.cs (mod), Enocean.Core/EEps/EEP.cs (mod), Enocean.Core/Packets/Packet.cs (mod), Enocean.Test/EepCatalogTest.cs (new)
do: csproj : `EEP.xml` en `EmbeddedResource` (`LogicalName="EEP.xml"`), sans copie en sortie, entrée `Data\EEP.xml` supprimée, `InternalsVisibleTo` `Enocean.Test`. `EepCatalog.Load` lève `InvalidDataException` nommant `EEP.xml` (cause en `InnerException`) si le flux est absent, tronqué ou sans telegram.
do: `internal EEP(Lazy<EepCatalog> catalog, ILogger? logger)` sans chargement, utilisé par `Packet.m_EEP` ; `public EEP(ILogger? logger = null)` charge tout de suite. `FindProfil`, `GetValues`, `SetValues` et `DiscoverFromRorg` lisent `catalog.Value` ; supprimer `init_ok`, `InitOk` et le `catch`.
do: tests rouges d'abord, via `IsolatedCore` et un répertoire courant temporaire (restauré en `finally`) : AC2 en répertoire vide, `EEP.xml` différent ignoré (A1), deux chargements simultanés ; catalogue tronqué injecté dans une sous-classe de `RadioPacket` par `m_EEP`.
covers: AC2, AC3
uc: UC2, UC2-A1, UC2-A2, UC2-E1, UC3-E2, UC4-E1
test: unit Enocean.Test/EepCatalogTest.cs (`UC2_E1_…` AC3 décodage ; `UC3_E2_…` découverte ; `UC4_E1_…` `SelectEEP` lève, aucune trame construite) — `fx run test-one --filter "FullyQualifiedName~EepCatalogTest"`, puis `fx run test`
deps: T2, T7   parallel: no   agent: factory:dotnet-engineer
## T9 — H4 : files sûres entre fils et arrêt idempotent
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Core/Communicators/SerialCommunicator.cs (mod), Enocean.Test/CommunicatorConcurrencyTest.cs (new), Enocean.Test/SerialCommunicatorTest.cs (mod)
do: tests d'abord, 10 exécutions avant correction notées dans `bugs-evidence.md` : AC5 (4 fils × 2 500 `Send` pendant `Run` de `SimulatedSerialCommunicator`, fil et rang encodés dans les données, ordre vérifié par fil), AC6 (`Receive.TryDequeue` pendant `Parse()`), délai de garde de 30 s.
do: `_Transmit`, `_Receive` et leurs propriétés en `ConcurrentQueue<Packet>` ; `GetFromSendQueue` et `BaseId` passent à `TryDequeue`, sans `catch` ; délais et remise en file de `BaseId` inchangés.
do: remplacer `_StopFlag` par un `int` privé : `Stop()` pose l'arrêt par `Interlocked.Exchange` avant de lever `StopFlagEvent`, une seule fois ; `StopFlag` le lit par `Volatile.Read`, `Run` lit `StopFlag`.
covers: AC5, AC6, AC7
uc: UC1-A2, UC4-A1, UC6, UC6-A2
test: unit Enocean.Test/CommunicatorConcurrencyTest.cs et Enocean.Test/SerialCommunicatorTest.cs (`UC6_A2_…` second arrêt sans effet, paquets en attente non envoyés) — `fx run test-one --filter "FullyQualifiedName~CommunicatorConcurrencyTest|FullyQualifiedName~SerialCommunicatorTest"`
deps: T3, T6   parallel: no   agent: factory:dotnet-engineer
## T10 — Refactoring du code touché par H1 à H4
files: Enocean.Core/Communicators/Communicator.cs (mod), Enocean.Core/EEps/EEP.cs (mod)
do: `Communicator` : extraire de `Parse()` la remise d'un paquet (réponse UTE, puis callback ou file) dans une méthode privée ; retirer de `Send` le test de type redondant.
do: `EEP` : `FindProfil`, `GetValues` et `SetValues` sans garde doublée ni code commenté.
do: comportement et API publique inchangés, aucun test modifié, solde de lignes négatif ou nul ; ne pas toucher aux écarts I1 à I9 ni M3 à M10 hors de ces méthodes.
covers: enabler — Scope In 4, refactoring limité au code des corrections
test: non-régression Enocean.Test (tous les tests, sans modification) — `fx run test`, puis `fx run lint`
deps: T8, T9   parallel: no   agent: factory:dotnet-engineer

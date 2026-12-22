# ARCH-CHECK — ONBOARD-20261222 (référence initiale, solution entière)

**Verdict : non conforme** — 0 critical, 4 high, 10 medium, 9 info (23 violations).
La structure est saine : graphe de projets correct, aucun cycle, aucun paquet sous licence commerciale. Les écarts sérieux portent sur l'exécution : état partagé, threads et chargement de `EEP.xml`.

Méthode : lecture du code et recherche textuelle. Le serveur MCP Roslyn n'était pas connecté ; ni build ni test n'ont été lancés. Les constats de comportement sont donc déduits du code, pas reproduits.

## 1. Style de référence (`inferred`)

Aucun ADR, ni `CLAUDE.md`, ne nomme de style. Style détecté : **bibliothèque de protocole en couches techniques**, portée de `kipe/enocean` (Python), avec un hôte console de démonstration. Ce n'est ni VSA, ni Clean, ni DDD, ni Modular Monolith : il n'y a pas de cas d'usage, d'endpoint, de base de données ni d'injection de dépendances.

Preuves :
- `Enocean.Console` → `Enocean.Core` ← `Enocean.Test` (`ProjectReference` : `Enocean.Console.csproj:16`, `Enocean.Test.csproj:20`) ; `Enocean.Core` ne référence aucun projet.
- Dossiers par rôle technique, dépendances de namespaces dans un seul sens :

```
Communicators → Packets → EEps → racine (Constants, Utils, CRC8, StateItem)
```

Règles retenues pour les prochaines fonctionnalités (R1 et R2 sont respectées ; R3 à R7 sont les règles que le modèle impose, avec leurs écarts en section 2) :

| Règle | Énoncé |
|---|---|
| R1 | `Core` ne dépend d'aucun hôte (console, API) ; un hôte ne contient pas de logique de protocole. |
| R2 | Les dépendances internes suivent le sens ci-dessus ; `System.IO.Ports` reste dans `Communicators`. |
| R3 | Pas d'état statique modifiable ; le catalogue EEP est chargé une fois, puis en lecture seule. |
| R4 | Un `Communicator` est la frontière entre threads : files sûres, aucune exception perdue. |
| R5 | Le comportement de référence est celui de la bibliothèque Python (`CLAUDE.md`) ; tout écart est voulu et testé. |
| R6 | L'API publique n'expose pas l'état interne modifiable. |
| R7 | Les valeurs produites ne dépendent ni de la culture, ni du répertoire courant. |

La grille de sévérité de la commande vise des solutions web. Les constats hors grille sont classés selon leur effet sur un hôte qui utiliserait la bibliothèque.

## 2. Violations

### High

| # | Emplacement | Règle | Constat | Correction |
|---|---|---|---|---|
| H1 | `Enocean.Core/Communicators/Communicator.cs:88-118` | R5 | **Boucle infinie sur une trame au CRC invalide.** `_Buffer = buffer` n'est exécuté que dans la branche `OK` (ligne 116). Sur `CRC_MISMATCH`, `ParseMsg` relit sans fin le même tampon et la réception se bloque. La version Python réaffecte toujours le tampon. Aucun test ne passe par `Communicator.Parse()` avec un CRC faux. | Affecter `_Buffer` juste après `ParseMsg`, quel que soit le statut. À traiter par `/factory:bugfix`, avant toute fonctionnalité. |
| H2 | `Enocean.Core/EEps/EEP.cs:35`, `:62-66` ; `Enocean.Core/Packets/Packet.cs:31` | R3, R7 | `EEP.xml` est ouvert par chemin relatif au répertoire courant, au premier paquet créé. Un échec est avalé : le décodage renvoie des résultats vides et aucun appelant ne lit `InitOk`. `FileStream(path, FileMode.Open)` demande aussi l'accès en écriture : un fichier en lecture seule ou deux chargements simultanés échouent. | Ressource embarquée dans l'assembly, chargée une fois (`Lazy<T>`), avec échec explicite. |
| H3 | `Enocean.Core/EEps/EEP.cs:11,15,23-27` ; `Enocean.Core/EEps/EEPDiscover.cs:9,26` | R3 | Catalogue partagé entre un cache statique (`telegrams`) et un champ d'instance (`xml_telegrams`). Seule l'instance qui charge le fichier remplit `xml_telegrams` : `DiscoverFromRorg` renvoie `null` pour toutes les suivantes. Comme chaque `Packet` crée son `EEP`, la découverte ne marche que pour le premier paquet du processus (appels : `Enocean.Console/Program.cs:27,47`). Aucun test ne couvre `DiscoverFromRorg`. | Un seul catalogue immuable, utilisé par `FindProfil` et `DiscoverFromRorg`. |
| H4 | `Enocean.Core/Communicators/Communicator.cs:19-22,56,73,104` ; `Enocean.Core/Communicators/SerialCommunicator.cs:62-66` | R4, R5 | `Queue<Packet>` non synchronisée, utilisée par trois threads : appelant (`Send`), réception série (réponse UTE, ligne 104) et boucle `Run`. `_StopFlag` est un `bool` simple. Le `catch` nu de `GetFromSendQueue` (ligne 61) masque une éventuelle corruption. Python utilise `queue.Queue` et `threading.Event`. | `Channel<Packet>` ou `ConcurrentQueue<Packet>`, et `CancellationToken` pour l'arrêt. |

### Medium

| # | Emplacement | Règle | Constat | Correction |
|---|---|---|---|---|
| M1 | `Enocean.Core/Communicators/SerialCommunicator.cs:62-81` ; `Communicator.cs:53-63` | R4 | `Run` tourne sans pause et lève puis avale une exception à chaque tour quand la file est vide : un cœur occupé en permanence. En Python, la lecture série (délai de 0,1 s) cadence la boucle. | Attente bloquante ou asynchrone sur la file (se règle avec H4). |
| M2 | `Enocean.Core/Communicators/SerialCommunicator.cs:41` ; `Communicator.cs:113-116` | R4 | `Parse()` est appelé hors du `try`, sur le thread de réception : une exception du callback ou de l'analyse n'est pas gérée et peut arrêter le processus. Le callback s'exécute avant l'avancée du tampon, donc la trame serait relue. | Avancer le tampon d'abord, puis isoler et journaliser les erreurs du callback. |
| M3 | `Enocean.Core/Communicators/Communicator.cs:122-165` | R5 | Le getter `BaseId` envoie une commande puis bloque jusqu'à 10 s (`Thread.Sleep(1000)`, contre 0,1 s par essai en Python). Avec un callback, les paquets n'entrent jamais dans `_Receive` : il ne peut pas aboutir. | Méthode asynchrone explicite avec délai ; réponse captée avant l'aiguillage vers le callback. |
| M4 | `Enocean.Core/Packets/Packet.cs:18,342` ; `Enocean.Core/Communicators/SerialCommunicator.cs:16` | R3 | Logger statique de `Packet`, remplacé par chaque `SerialCommunicator` : le dernier créé gagne. `SetLogger` étant `internal`, un hôte sans port série ne peut pas le définir. | Logger passé par instance ou par l'analyseur. |
| M5 | `Enocean.Core/Communicators/Communicator.cs:25,27-29` ; `Enocean.Core/EEps/EEP.cs:17` ; `Enocean.Core/Packets/UTETeachInPacket.cs:18-21` | R6 | État interne modifiable exposé : champ public `_TeachIn`, files et tampon, dictionnaire statique des profils, `List<bool>` statiques servant de constantes. | Vues en lecture seule ; `InternalsVisibleTo` pour les tests qui manipulent `Buffer`. |
| M6 | `Enocean.Core/EEps/EEP.cs:247` | R7 | `StateItem.value` est formaté selon la culture du thread (`26,7` ou `26.7`), alors que l'échelle est lue en `InvariantCulture`. `EEPTest.cs:37` relit avec la même culture et ne voit pas l'écart. | `ToString(CultureInfo.InvariantCulture)` ; à terme, une valeur numérique typée. |
| M7 | `Enocean.Core/Communicators/SerialCommunicator.cs:7-10` | R4 | Possède un `SerialPort` sans implémenter `IDisposable`, et ne se désabonne pas de `DataReceived`. | Implémenter `IDisposable`. |
| M8 | `enocean.api.sln:6` ; `Enocean.Console/Enocean.Console.csproj:16` ; `Enocean.Test/Enocean.Test.csproj:20` | R7 | Chemins `Enocean.core\` alors que Git suit `Enocean.Core/` : restauration impossible sur un système sensible à la casse (CI Linux). | Corriger la casse des trois chemins. |
| M9 | `TargetFramework` des 3 csproj (`Enocean.Core.csproj:4`, `Enocean.Console.csproj:5`, `Enocean.Test.csproj:4`) | Support | `net8.0` n'est plus supporté depuis le 10/11/2026 : plus de correctifs de sécurité. | Décider du passage à .NET 10 LTS (support jusqu'en novembre 2028). |
| M10 | `Enocean.Test/` (absence) ; `Enocean.Core/Communicators/SerialCommunicator.cs:17` | Garde-fou | Aucun test d'architecture. `SerialCommunicator` crée son `SerialPort` et n'a aucun test. | Voir section 4. |

### Info

| # | Emplacement | Constat |
|---|---|---|
| I1 | `Enocean.Core/Enocean.Core.csproj:10,12,17-19` | `Newtonsoft.Json` n'est utilisé nulle part ; `Microsoft.Extensions.Logging` est superflu (`Abstractions` suffit) ; `Data\EEP.xml` n'existe pas. |
| I2 | `Enocean.Core/EEps/EnoceanModel.cs:21,40,119` ; `EEP.cs:71,127` | Les classes de désérialisation XML font partie de l'API publique ; `Enum` et `Range` masquent les types de `System`. |
| I3 | `Enocean.Core/Packets/Packet.cs:84-98` | `Equals` compare le contenu, `GetHashCode` l'identité : `HashSet` et `Dictionary` donneront des résultats faux. |
| I4 | `Enocean.Core/Utils.cs:76-89` ; `Packet.cs:262` | `Utils.Reverse` modifie le tableau reçu ; `Create` ajoute `CMD` au dictionnaire de l'appelant. |
| I5 | `Enocean.Core/Packets/Packet.cs:334` | Longueur convertie en `byte` avant `>> 8` : l'octet de poids fort vaut toujours 0, donc une trame de plus de 255 octets est fausse. |
| I6 | `Enocean.Core/Communicators/Communicator.cs:98` | `DateTime.Now` (heure locale, non testable) ; préférer `TimeProvider`. |
| I7 | `EEP.cs:64,394,408` ; `SerialCommunicator.cs:36,72,77` | Journaux interpolés sans l'exception complète ; `throw new Exception` non typé. |
| I8 | `Enocean.Console/Program.cs:16-67`, `Material.cs:7-15` | Registre de matériels et apprentissage UTE codés dans la démonstration : à déplacer dans `Core` si une fonctionnalité en a besoin, pas à recopier. |
| I9 | racine du dépôt (absence) | Pas de fichier de licence. Le projet d'origine est sous MIT, qui demande de conserver sa notice de copyright dans les copies : à vérifier avec le propriétaire du dépôt. |

## 3. Conforms

- Sens des références de projets et des namespaces ; aucun cycle.
- `System.IO.Ports` n'est utilisé que dans `Communicators/SerialCommunicator.cs`.
- `Enocean.Core` ne référence ni ASP.NET Core, ni EF Core, ni la console.
- Aucun paquet de la liste des pièges de licence.
- Sans objet : autorisation des endpoints, dépendances captives, fuites entre modules, accès aux données.

## 4. Tests d'architecture proposés (tâche séparée, à valider)

En MSTest dans `Enocean.Test`, par réflexion ou lecture des sources, sans nouveau paquet. Chaque règle a un cas de violation volontaire qui doit être signalé, et un contrôle que l'analyse a bien trouvé des types.

1. **Sens des couches (R2)** — violation : un type factice de `EEps` qui référence `Packets`.
2. **Pas d'état statique modifiable (R3)** — violation : un type factice avec un champ `static` non `readonly`.
3. **Pas de champ public d'instance (R6)** — violation : un type factice avec un champ public.
4. **Chemins de projets à la casse exacte (M8)** — violation : un chemin factice à la casse fausse.

Les règles 2 et 3 échoueront tant que H3, M4 et M5 ne sont pas corrigés : les activer avec ces corrections.

## 5. Ordre conseillé

1. H1, isolé et court.
2. H2 et H3 ensemble (même catalogue), puis H4 et M1 ensemble (mêmes files).
3. M8 avant toute CI Linux ; M9 avant d'ajouter un hôte.

Si la première fonctionnalité est une API, comme le suggère le nom de la solution : créer un projet hôte séparé qui référence `Enocean.Core`, et décider de son style dans un ADR. H1 à H4 sont des prérequis, car un service de longue durée les rencontrera tous.

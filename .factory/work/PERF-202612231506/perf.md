# PERF-202612231506 — Découpage du message reçu

## Cible

`Packet.ParseMsg` (`Enocean.Core/Packets/Packet.cs:127`) et la boucle `Communicator.Parse`
(`Enocean.Core/Communicators/Communicator.cs:100`) : du tampon d'octets reçu aux paquets livrés.

Hors cible : décodage des profils EEP, `BitArray`, construction des trames (`Build`), lecture du port série.
La signature publique `(PARSE_RESULT, List<byte>, Packet?) ParseMsg(List<byte>)` et `CRC8.Calc(byte[])` restent.

## Comportements à verrouiller

- AC1 Tampon vide ou sans 0x55 : `INCOMPLETE`, reste vide (le bruit est jeté), paquet nul.
- AC2 Bruit avant 0x55 : ignoré, la trame qui suit est décodée ; si elle est incomplète, le reste commence à 0x55.
- AC3 En-tête tronqué (0x55 suivi de 0 à 2 octets) : `INCOMPLETE`, reste conservé depuis 0x55, aucune exception propagée.
- AC4 Trame tronquée à chaque longueur possible : `INCOMPLETE`, reste identique au tampon depuis 0x55.
- AC5 CRC d'en-tête faux, puis CRC de données faux : `CRC_MISMATCH`, trame entière consommée selon la longueur annoncée, octets suivants conservés.
- AC6 Trame trop courte : `TOO_SHORT`, trame consommée, suite conservée ; le CRC est contrôlé avant la longueur.
- AC7 Trame valide : `OK`, bon sous-type (`RadioPacket`, `UTETeachInPacket`, `ResponsePacket`, `EventPacket`, `Packet`), `Data`, `Optional` et reste exacts ; longueur de données sur 2 octets (> 255) comprise.
- AC8 La liste passée à `ParseMsg` n'est jamais modifiée ; reste, `Data` et `Optional` sont des listes indépendantes d'elle et entre elles, modifiables sans effet croisé.
- AC9 Tampon nul : même type d'exception qu'aujourd'hui.
- AC10 `Communicator.Parse` : plusieurs trames dans un tampon livrées dans l'ordre, trames rejetées sautées, reste incomplet gardé dans `Buffer`, retour `INCOMPLETE`.
- AC11 Flux découpé en morceaux arbitraires (octet par octet compris) : mêmes paquets, même ordre que reçu d'un bloc.
- AC12 Rappel qui lève : exception propagée, trame fautive déjà retirée de `Buffer`, trames suivantes décodées à l'appel suivant. État de `Buffer` vu depuis le rappel : trame en cours déjà retirée.
- AC13 Journal : tampon en hexadécimal au niveau Information (avant retrait du bruit), erreurs de CRC et de longueur : mêmes messages, niveaux et ordre ; rien pour un tampon sans 0x55.
- AC14 `CRC8.Calc` : valeurs de référence, tableau vide = 0.

## Mesures

BenchmarkDotNet, `time_ns` et `alloc_bytes`, tampons à graine fixe, sans journal (cas par défaut).

- M1 `ParseMsg`, une trame radio BS4 (24 octets) : cas courant.
- M2 `ParseMsg`, en-tête incomplet (2 octets) : réception morcelée.
- M3 `Communicator.Parse`, 10 trames dans le tampon.
- M4 `Communicator.Parse`, 170 trames (environ 4 Ko, taille du tampon de lecture par défaut) : rafale ou retard de lecture.
- M5 `ParseMsg`, une trame de type sans décodage propre (24 octets) : isole le découpage du coût de `RadioPacket.Parse`.
- M6 `ParseMsg`, trame de M1 avec un journal branché dont le niveau minimal est Warning (branché par le constructeur public de `SerialCommunicator`).

Projet de mesure à créer : `tests/Enocean.Benchmarks` (BenchmarkDotNet 0.15.8, net10.0), ajouté à la solution, hors exécution des tests.

## Candidats

- O1 `Enocean.Core/Packets/Packet.cs:136` et `:157` — tampon restant recopié deux fois par trame — coût quadratique supprimé sur M3 et M4 (découpage interne sur `ReadOnlySpan<byte>`, position avancée dans `Communicator.Parse`)
- O2 `Enocean.Core/Packets/Packet.cs:140` — exception attrapée pour un en-tête incomplet — test de longueur, gain sur M2
- O3 `Enocean.Core/Packets/Packet.cs:156` — copie intermédiaire `msg` puis `data` et `opt_data` par LINQ — tranches de `Span`, gain sur M1 et M5
- O4 `Enocean.Core/Packets/Packet.cs:163` et `:168` — tableau temporaire par CRC — `CRC8.Calc(ReadOnlySpan<byte>)` ajouté en interne, gain sur M1 et M5
- O5 `Enocean.Core/Packets/Packet.cs:134` — `ToHexString` évalué même si le niveau Information est coupé — `IsEnabled`, gain sur M6 seulement ; sans effet si le niveau Information est actif

## Résultats

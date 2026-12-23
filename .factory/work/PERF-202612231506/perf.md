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

Protocole : `--job medium` (2 processus, 15 itérations). Le job par défaut donnait un écart de 6 % sur M3 entre deux
passes du même code ; avec `medium`, deux passes de référence ne montrent aucun écart significatif (4,6 % au plus).

## Candidats

- O1 `Enocean.Core/Packets/Packet.cs:136` et `:157` — tampon restant recopié deux fois par trame — coût quadratique supprimé sur M3 et M4 (découpage interne sur `ReadOnlySpan<byte>`, position avancée dans `Communicator.Parse`)
- O2 `Enocean.Core/Packets/Packet.cs:140` — exception attrapée pour un en-tête incomplet — test de longueur, gain sur M2
- O3 `Enocean.Core/Packets/Packet.cs:156` — copie intermédiaire `msg` puis `data` et `opt_data` par LINQ — tranches de `Span`, gain sur M1 et M5
- O4 `Enocean.Core/Packets/Packet.cs:163` et `:168` — tableau temporaire par CRC — `CRC8.Calc(ReadOnlySpan<byte>)` ajouté en interne, gain sur M1 et M5
- O5 `Enocean.Core/Packets/Packet.cs:134` — `ToHexString` évalué même si le niveau Information est coupé — `IsEnabled`, gain sur M6 seulement ; sans effet si le niveau Information est actif

## Résultats

- O1 — gardé — M4 : 120,9 → 96,2 µs (-20,5 %), 1 101 608 → 718 768 octets (-34,8 %) ; M5 : -34,3 % de temps ; aucune régression mesurée. Une copie du reste par trame demeure : `Buffer` est public et déjà avancé pendant le rappel (AC8, AC12), le coût sur une rafale reste donc quadratique.
- O2 — gardé — M2 : 1310 → 7 ns (-99,5 %), 400 → 64 octets (-84,0 %) ; autres cas sans écart significatif.
- O5 — gardé (compromis accepté par l'utilisateur) — M6 : 1214 → 379 ns (-68,8 %), 3760 → 2176 octets (-42,1 %) ; REGRESSED M2 : 6,998 → 7,444 ns (+6,4 %, soit 0,4 ns).
- O3 — gardé (compromis accepté par l'utilisateur) — M1 : 387 → 314 ns (-18,9 %), -21,3 % d'octets ; M4 : 99,0 → 81,0 µs (-18,2 %) ; M5 : 141 → 68 ns (-51,9 %) ; REGRESSED M2 : 7,444 → 8,857 ns (+19,0 %, soit 1,4 ns). Pour O4, l'utilisateur accepte d'avance une perte de moins de 5 ns sur M2 seul.
- O4 — gardé — M5 : 67,8 → 60,1 ns (-11,4 %), 568 → 488 octets (-14,1 %) ; autres cas sans écart significatif.

Mesure finale contre le code d'origine (`PERF keep`, 12 améliorations, 0 régression) :

| Cas | Temps avant | Temps après | Écart | Octets avant | Octets après | Écart |
|---|---|---|---|---|---|---|
| M1 une trame radio | 452 ns | 309,8 ns | -31,5 % | 2 400 | 1 632 | -32,0 % |
| M2 en-tête incomplet | 1 331 ns | 8,9 ns | -99,3 % | 448 | 64 | -85,7 % |
| M3 10 trames | 5 309 ns | 3 822 ns | -28,0 % | 26 408 | 17 648 | -33,2 % |
| M4 170 trames | 120,9 µs | 84,5 µs | -30,1 % | 1 101 608 | 626 288 | -43,1 % |
| M5 trame sans décodage | 208,2 ns | 59,9 ns | -71,3 % | 1 256 | 488 | -61,1 % |
| M6 M1, journal niveau Warning | 1 290 ns | 301,8 ns | -76,6 % | 3 984 | 1 632 | -59,0 % |

# Revue .NET — PERF-202612231506 (découpage du message reçu)

Diff relu : `59ad985..0179705`, `Enocean.Core/Packets/Packet.cs` (`ParseMsg`) et `Enocean.Core/CRC8.cs`.

**Verdict : approve.** Aucun écart de comportement trouvé entre l'ancien et le nouveau code pour les usages normaux.

## Critical

Aucun.

## Major

Aucun.

## Minor

Aucun.

## Différences théoriques, sans correction demandée

- `Packet.cs:137` : le dump hexadécimal dépend maintenant de `IsEnabled(Information)`. Un `ILogger` qui répond `false` mais écrit quand même dans `Log` ne le recevrait plus. Un tel journal contredit le contrat de `IsEnabled`, et Microsoft recommande cette garde (CA1873). Changement O5, accepté par l'utilisateur.
- `Packet.cs:130` : la position de 0x55 est calculée avant l'appel au journal, alors que l'ancien code la recherchait après. Le résultat ne change que si le journal modifie lui-même la liste reçue, ce que rien ne fait dans le dépôt.

## Verified OK

- **En-tête incomplet** : l'ancien `catch` n'attrapait que l'accès hors limites à `buf[1]` à `buf[3]`, soit moins de 4 octets depuis 0x55. Le test `available < 4` couvre exactement ce cas.
- **Bornes** : `msg_len` vaut au plus 65 797, sans débordement. Toutes les tranches restent dans `frame`, y compris sans données ni optionnel. Un reste vide (`GetRange(Count, 0)`) est valide.
- **Durée de vie du Span** : aucun appel à du code extérieur entre `AsSpan` et la dernière lecture de `frame`. Réaffecter `buf` ne touche pas la liste d'origine.
- **Indépendance des listes** : le reste, `Data` et `Optional` sont toujours de nouvelles listes, même vides. Il n'y a ni tampon partagé ni `ArrayPool`.
- **Ordre** : CRC d'en-tête, CRC de données, puis longueur ; mêmes messages, mêmes niveaux, trame consommée dans les mêmes cas.
- **Exceptions** : `ParseMsg(null)` et `CRC8.Calc(null)` lèvent toujours `NullReferenceException` (`msg.Length` est évalué avant `AsSpan`).
- **Concurrence** : `Communicator.Parse` est inchangé. Un ajout concurrent dans `Buffer` ne modifie pas les octets déjà vus par le Span. Le champ statique `logger` est relu avec `?.` après `IsEnabled`.
- **Culture et paresse** : le format `X2` est inchangé, et aucune énumération différée ne sort de la méthode.
- **API publique** : signatures inchangées, `CRC8.Compute` est `internal`.
- **Tests** : aucun fichier de test ou de mesure modifié depuis `59ad985`. Les cas limites ci-dessus sont couverts (AC1 à AC9, AC13, AC14), sauf les deux différences théoriques.

## Préexistant (hors verdict)

- `Packet.Build` convertit la longueur des données en `byte` : au-delà de 255 octets, la longueur annoncée est fausse.
- Un 0x55 parasite fait attendre la longueur qu'il annonce avant tout contrôle de CRC. Ce comportement est figé par un test.

## Coverage

- **AC** : AC1 à AC9, AC13 et AC14 comparés au code et aux tests lus. AC10 à AC12 vérifiés par lecture de `Communicator.Parse`, sans relire leurs tests.
- **Fichiers relus** : `Packet.cs`, `CRC8.cs`, `Communicator.cs`, `SerialCommunicator.cs`, `Utils.cs` (partie hexadécimale), trois fichiers de tests de caractérisation.
- **Standards** : `CLAUDE.md`, `factory:dotnet-architecture`, `backend-csharp-opisto` (résumé seul : `docs/standards/backend-csharp-opisto.md` est absent du dépôt).
- **Calibrage** : `net10.0`, `Nullable` activé, pas d'EF Core.
- **Schéma de base** : sans objet ; artefact SQL de revue : `absent`.
- **Roslyn** : contrôles non exécutés, serveur MCP non connecté ; remplacés par `git grep` et lecture.
- **Non exécuté** : ni les tests ni les mesures n'ont été relancés ; les chiffres de `perf.md` n'ont pas été revérifiés.

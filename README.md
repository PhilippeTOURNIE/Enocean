# Enocean
Convert to c#  https://github.com/kipe/enocean

## Utilisation
- Socle : .NET 10 (`net10.0`).
- Le catalogue des profils (`EEP.xml`) est embarqué dans la bibliothèque : un `EEP.xml` placé dans le répertoire de lancement est ignoré. S'il est illisible, le décodage, la découverte, la construction d'une trame et `new EEP()` lèvent `InvalidDataException`.
- Une trame complète dont la somme de contrôle est invalide est rejetée, la réception continue avec les suivantes.
- Un champ absent d'une trame tronquée est absent du résultat du décodage : lire les valeurs avec `TryGetValue`.
- `Communicator.Transmit` et `Communicator.Receive` sont des `ConcurrentQueue<Packet>`. `Stop()` peut être appelé avant ou pendant `Run()`.

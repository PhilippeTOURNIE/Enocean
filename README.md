# Enocean
Convert to c#  https://github.com/kipe/enocean

## Utilisation
- Socle : .NET 10 (`net10.0`).
- Le catalogue des profils (`EEP.xml`) est embarqué dans la bibliothèque : un `EEP.xml` placé dans le répertoire de lancement est ignoré. S'il est illisible, le décodage, la découverte, la construction d'une trame et `new EEP()` lèvent `InvalidDataException`.
- Une trame complète dont la somme de contrôle est invalide est rejetée, la réception continue avec les suivantes.
- Un champ absent d'une trame tronquée est absent du résultat du décodage : lire les valeurs avec `TryGetValue`.
- `Communicator.Transmit` et `Communicator.Receive` sont des `ConcurrentQueue<Packet>`. `Stop()` peut être appelé avant ou pendant `Run()`.

## Base ID et apprentissage
- `await communicator.RequestBaseIdAsync()` rend les 4 octets du Base ID, en interrogeant le module s'il n'est pas encore connu ; la commande est envoyée par `Run()`. Sans réponse valide en 10 s, ou à l'arrêt, le résultat est `null`, sans exception.
- Une réponse ne termine la demande qu'une fois sa commande écrite sur la liaison (une réponse lue pendant l'écriture est retenue jusque-là), et pas si elle est la première trame lue après une resynchronisation (octets ignorés, somme de contrôle fausse, trame coupée par un silence) ; le paquet est tout de même remis. La demande peut alors se terminer à `null` après 10 s : l'application la renouvelle. Sans `Run()`, la commande compte comme écrite dès qu'elle est retirée par `GetFromSendQueue()`.
- Lire `communicator.BaseId` n'envoie aucune demande : la valeur est `null` tant que le Base ID est inconnu.
- Une valeur fixée à la main dans `BaseId` l'emporte sur celle du module : la demande en cours se termine avec elle et la réponse reçue ensuite ne la remplace pas.
- Ne pas attendre le résultat de `RequestBaseIdAsync()` dans le callback : celui-ci s'exécute pendant la réception.
- La réponse à une demande d'apprentissage UTE exige un Base ID connu. Sans callback, l'apprentissage est actif par défaut ; avec un callback, fixer `TeachIn = true` pour répondre.

# Changelog

Format inspiré de [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/). Changements visibles pour une application qui utilise `Enocean.Core`.

## [Unreleased]

Depuis l'étiquette `1.0`.

### Changements incompatibles

- **Lire `BaseId` n'interroge plus le module** : la propriété rend la valeur connue, ou `null`. L'ancien code compile toujours, mais n'obtient plus le Base ID.
  À faire : appeler `await communicator.RequestBaseIdAsync()` une première fois et prévoir un résultat `null` (pas de réponse valide en 10 s, ou arrêt). Ne pas attendre ce résultat dans le callback.
- **Avec un callback, l'apprentissage UTE est désactivé par défaut** : sans activation, l'équipement ne reçoit pas de réponse. Sans callback, rien ne change.
  À faire : `communicator.TeachIn = true;` pour répondre aux demandes.
- **`Transmit` et `Receive` sont des `ConcurrentQueue<Packet>`** au lieu de `Queue<Packet>`.
  À faire : remplacer `Dequeue()` par `TryDequeue(out var packet)`.
- **.NET 10 est requis** (`net10.0` au lieu de `net8.0`).
- **`EEP.Telegrams` et `EEP.InitOk` sont retirés** : un catalogue illisible provoque une erreur qui nomme `EEP.xml`.
- **Classes dérivées de `Communicator`** : le champ `_StopFlag` est retiré ; lire `StopFlag` et appeler `Stop()`.

### Ajouté

- `RequestBaseIdAsync()` : demande le Base ID sans bloquer, avec ou sans callback.
- Construction de la solution sous Linux à chaque push (GitHub Actions).

### Modifié

- Le catalogue `EEP.xml` est embarqué dans la bibliothèque : il est trouvé quel que soit le répertoire de lancement.
- Une valeur fixée à la main dans `BaseId` l'emporte sur celle du module, même pendant une demande.
- Une trame incomplète est abandonnée après 100 ms de silence.
- Les trames trop courtes pour leur type sont rejetées.
- `Newtonsoft.Json` n'est plus une dépendance.

### Corrigé

- Une trame altérée ne bloque plus la réception et ne fait plus perdre les trames suivantes.
- La boucle de traitement n'occupe plus le processeur au repos.
- Les files d'envoi et de réception sont utilisables depuis plusieurs fils ; `Stop()` peut être appelé plusieurs fois.
- La découverte de profils donne le même résultat pour tous les paquets, pas seulement le premier.
- Le profil A5-13-01 du catalogue est corrigé.
- La longueur est exacte pour une trame construite avec plus de 255 octets de données.
- Les chemins de projet respectent la casse : la solution se construit sous Linux.

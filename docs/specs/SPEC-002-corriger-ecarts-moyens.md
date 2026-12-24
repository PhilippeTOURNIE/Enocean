# SPEC-002 — Corriger les écarts moyens : boucle au repos, Base ID et construction sous Linux
Status: draft | Source: docs/backlog/SPEC-002-corriger-ecarts-moyens.md | Slice: MVP
Domain: communication-radio

## Problem
Le propriétaire du dépôt ne peut pas laisser tourner la bibliothèque sans occuper le poste, obtenir le Base ID de façon fiable ni construire la solution sous Linux.

État du code après la PR #3 (déduit à la lecture) :
- M1 : la boucle de traitement tourne sans pause quand la file d'envoi est vide.
- M3 : une première lecture du Base ID, file de réception vide, rend « aucun Base ID » sans attendre la réponse ; des paquets en file la font attendre 1 s chacun, 10 s au plus, et changent leur ordre ; avec un callback, elle n'aboutit jamais.
- M8 : trois chemins de projet écrivent `Enocean.core` au lieu de `Enocean.Core`.

## Scope
In : M1, M3, M8 ; activation explicite de l'apprentissage UTE avec un callback (R5).
Out :
- Tranche suivante : M2, M4, M5, M6 et M7.
- Les bugs graves H1 à H4 et la mise à niveau du socle, traités par SPEC-001.
- Les écarts moyens M9 et M10 et les écarts mineurs I1 à I9.
- Tout écart, ou partie d'écart, déjà corrigé par SPEC-001 au moment de la spec : à retirer (dont, pour M3, le refus d'une réponse antérieure à la demande, livré par la PR #3).
- Nouveaux usages, nouvelle interface utilisateur, nouveaux profils EnOcean.
- Essai sur matériel.

Unchanged : valeurs décodées, octets des trames construites, remise au callback ou à la file de réception, Base ID fixé à la main, réponse UTE seulement si le Base ID est connu, réponse UTE sans callback avec l'apprentissage actif par défaut (AC10 de SPEC-001), ordre d'envoi (AC5 de SPEC-001), arrêt de la boucle en moins de 1 s (AC7 de SPEC-001), paquets non envoyés à l'arrêt, arrêt sur erreur d'envoi, fermeture du port en fin de boucle, abandon d'une trame incomplète après 100 ms de silence, construction sous Windows.

Changements :
- La lecture du Base ID, classée « Unchanged » par SPEC-001, est modifiée par R2.
- R5 remplace, avec un callback, SPEC-001 R6 : un utilisateur de callback qui comptait sur la valeur par défaut (Base ID fixé à la main, par exemple) doit désormais activer l'apprentissage.

## Business rules
- R1 [communication-radio-R5] : au repos, la boucle de traitement n'occupe pas le processeur du poste ; un paquet déposé part sans délai perceptible.
- R2 [communication-radio-R6] : la demande du Base ID ne bloque pas l'appelant et aboutit avec ou sans callback ; sans réponse valide en 10 s, ou à l'arrêt, elle se termine sans Base ID.
- R3 [communication-radio-R7] : seule une réponse valide (succès, 4 octets) reçue après la demande fournit le Base ID ; un Base ID connu est rendu sans nouvelle demande.
- R4 [communication-radio-R2] : chaque paquet envoyé ou reçu est traité exactement une fois, dans l'ordre, y compris pendant une demande du Base ID.
- R5 [communication-radio-R8, remplace communication-radio-R4] : avec un callback, la bibliothèque ne répond à une demande d'apprentissage UTE que si l'utilisateur a activé l'apprentissage explicitement ; sans callback, l'apprentissage garde le comportement actuel ; décodage et construction des trames restent ceux de la référence Python.

## UI states
none — bibliothèque sans interface graphique ; le démonstrateur console garde ses écrans et ses commandes.

## Validation
none — aucune saisie utilisateur.

## API contract
Aucune API HTTP. Dans les AC, [API] désigne l'interface publique de la bibliothèque, [E2E] la solution entière.
- Demande du Base ID : sans entrée ; l'appelant reprend la main, puis reçoit le résultat.
  - Succès : les 4 octets du Base ID, aussi remis au callback ou à la file avec la réponse du module.
  - Sans réponse valide en 10 s, ou à l'arrêt : aucun Base ID, sans erreur levée.
  - Deux demandes simultanées obtiennent la même valeur.
- Réponse d'apprentissage UTE avec un callback : l'activation explicite est la mise à « actif » de l'interrupteur d'apprentissage existant par l'utilisateur, à la création ou ensuite ; sa valeur par défaut (actif) ne compte pas. Le démonstrateur l'active déjà.
- Compatibilité : la forme de la lecture actuelle peut changer (seul utilisateur : le propriétaire).

## Authorization
none — bibliothèque locale, sans utilisateurs, rôles ni tenant.

## Data
Aucune donnée persistée, reprise ou sensible. Effets de bord : écritures sur le port série (dont la réponse UTE, restreinte par R5), journaux.

## Acceptance criteria
- AC13 [API] (R1): Given une boucle de traitement démarrée sur une liaison simulée, file d'envoi vide, When 5 s s'écoulent sans dépôt, Then la boucle a consommé moins de 250 ms de temps processeur.
- AC14 [API] (R1): Given une boucle de traitement au repos depuis 1 s, When un paquet est déposé, Then sa trame est écrite sur la liaison en moins de 100 ms.
- AC15 (withdrawn) [API] (R4): couvert par AC5 de SPEC-001.
- AC16 [API] (R2): Given un communicateur avec callback, sans Base ID connu, boucle active, When le Base ID est demandé, le module répondant `FF:87:CA:00`, Then la demande rend `FF:87:CA:00` au plus 1 s après la réponse, le callback ayant reçu cette réponse une fois.
- AC17 (withdrawn) [API] (R2): couvert par AC10 de SPEC-001 et par AC23.
- AC18 [API] (R2): Given un module silencieux, sans Base ID connu, When le Base ID est demandé, Then l'appelant reprend la main en moins de 100 ms, la demande restant en cours.
- AC19 [API] (R2): Given un module qui n'envoie rien, ou seulement une réponse en erreur, When le Base ID est demandé, Then la demande se termine sans Base ID entre 10 s et 10,5 s, sans exception.
- AC20 [API] (R2): Given une demande du Base ID en cours depuis 200 ms, module silencieux, When l'arrêt est demandé, Then la demande se termine sans Base ID en moins de 200 ms.
- AC21 [API] (R3): Given une demande terminée sans Base ID, dont la réponse `FF:80:00:01` est arrivée ensuite, When une seconde demande reçoit la réponse `FF:87:CA:00`, Then le module a reçu 2 demandes, la seconde rendant `FF:87:CA:00`.
- AC22 [API] (R3): Given un Base ID `FF:87:CA:00` déjà obtenu, When il est demandé à nouveau, Then il est rendu en moins de 100 ms, sans nouvelle demande au module.
- AC23 [API] (R4): Given un communicateur sans callback dont la file de réception contient les trames radio A, B, When le Base ID est demandé, le module envoyant une trame radio C puis la réponse, Then la file rend A, B, C, réponse dans cet ordre, chacun une seule fois.
- AC24 [E2E] (NFR1): Given un clone neuf du dépôt sous Linux avec le SDK .NET 10, When la construction automatisée restaure puis construit `enocean.api.sln`, Then elle se termine avec 0 erreur.
- AC25 [API] (R5): Given un communicateur avec callback, apprentissage non activé explicitement, Base ID `FF:87:CA:00` connu, When il reçoit une demande d'apprentissage UTE, Then aucune réponse n'est mise en file d'envoi, le callback ayant reçu la demande une fois.
- AC26 [API] (R5): Given un communicateur avec callback, apprentissage activé explicitement, Base ID `FF:87:CA:00` connu, When il reçoit une demande d'apprentissage UTE de `05:91:62:C6`, Then 1 réponse d'émetteur `FF:87:CA:00` vers `05:91:62:C6` est mise en file d'envoi.

## Non-functional
- NFR1 : la solution se construit sous Linux (M8), prouvé par une construction automatisée exécutée sous Linux, en échec avant correction.
- NFR2 : contrôle qualité réussi (`fx gate`), 0 avertissement, 100 % des tests réussis ; non-régression prouvée par tests automatisés seuls, sans matériel.
- NFR3 : M1, M3 et M8 chacun prouvés par un contrôle en échec avant correction (3/3), au plus tard le 2027-06-30.

## Assumptions
- A1 (withdrawn): remplacée par A11.
- A2 (withdrawn): remplacée par A12.
- A3 (assumed): « sans délai perceptible » vaut moins de 100 ms entre le dépôt et l'écriture — because la référence cadence sa boucle à 0,1 s.
- A4 (assumed): une demande faite depuis le callback rend la main ; attendre son résultat à l'intérieur du callback retient la réception et n'est pas garanti — because le callback s'exécute pendant la réception.
- A5 (assumed): sans boucle de traitement active, la demande reste en file d'envoi et la lecture se termine sans Base ID — because comportement actuel.
- A6 (assumed): les tests existants et le démonstrateur peuvent être adaptés à la nouvelle forme de lecture, sans changer les valeurs vérifiées — because l'interface publique est modifiable.
- A7 (withdrawn): remplacée par A13.
- A8 (confirmed): valider le 2027-06-30 — Q1
- A9 (confirmed): M1, M3, M8 d'abord, puis M2 et M4 à M7 — Q3
- A10 (confirmed): construction automatisée exécutée sous Linux — Q4
- A11 (confirmed): 10 s, pire cas actuel — Q5
- A12 (confirmed): ignorer la réponse tardive et envoyer une nouvelle demande — Q6
- A13 (confirmed): un écart non reproductible peut être écarté avec une justification écrite — Q7
- A14 (confirmed): avec un callback, réponse UTE seulement si l'utilisateur a activé l'apprentissage explicitement — Q8
- A15 (assumed): les bornes de temps des AC13, AC16, AC18, AC19 (tolérance de 0,5 s), AC20 et AC22 ne sont pas validées par le demandeur (Q2 sans objet) ; elles servent de bornes de test — because un AC exige une borne mesurable.
- A16 (assumed): la valeur par défaut de l'interrupteur ne vaut pas activation explicite — because une réponse d'apprentissage associe un équipement et doit alors résulter d'un choix de l'utilisateur.
- A17 (withdrawn): remplacée par A18.
- A18 (confirmed): non, sans callback le comportement actuel est conservé — Q9

## Open questions
- Q1: L'échéance du 2027-06-30, proposée faute d'échéance dans la demande, est-elle validée ? — options : valider le 2027-06-30 | fixer une autre date — recommended : valider le 2027-06-30 — statut : répondue (A8)
- Q2: Les seuils proposés (moins de 5 % d'un cœur à vide ; Base ID en 1 s au plus après la réponse) sont-ils validés ? — options : valider ces seuils | fixer d'autres seuils — recommended : valider ces seuils — statut : sans objet
- Q3: Le découpage est-il validé, ou les huit écarts doivent-ils être livrés ensemble ? — options : M1, M3, M8 d'abord, puis M2 et M4 à M7 | les huit ensemble — recommended : M1, M3, M8 d'abord, puis M2 et M4 à M7 — statut : répondue (A9)
- Q4: Comment prouver la construction sous Linux ? — options : construction automatisée exécutée sous Linux | contrôle automatisé de la casse des chemins seul — recommended : construction automatisée exécutée sous Linux — statut : répondue (A10)
- Q5: Si le module ne répond pas, combien de temps la demande du Base ID attend-elle avant de se terminer sans résultat ? (audit N1) — options : 1 s | 10 s, pire cas actuel — recommended : 1 s — statut : répondue (A11)
- Q6: Après une lecture sans résultat, que fait la lecture suivante d'une réponse tardive à la demande précédente ? (audit N2) — options : l'ignorer et envoyer une nouvelle demande | la retenir et la rendre sans nouvelle demande — recommended : l'ignorer et envoyer une nouvelle demande — statut : répondue (A12)
- Q7: Si un écart n'est pas reproductible par un contrôle automatisé, peut-il être écarté avec une justification écrite ? — options : oui | non, il doit être reproduit — recommended : oui — statut : répondue (A13)
- Q8: Avec un callback et un Base ID obtenu, la bibliothèque doit-elle répondre d'elle-même aux demandes d'apprentissage UTE, comme elle le fait sans callback ? (audit N3) — options : oui, même comportement avec et sans callback | non, seulement si l'utilisateur a activé l'apprentissage explicitement — recommended : oui, même comportement avec et sans callback — statut : répondue (A14)
- Q9: Faut-il exiger aussi une activation explicite de l'apprentissage sans callback, alors que l'interrupteur actuel est actif par défaut ? — options : non, sans callback le comportement actuel est conservé | oui, activation explicite dans les deux cas — recommended : non, sans callback le comportement actuel est conservé — statut : répondue (A18)
- Note: aucune ligne « validée » de `docs/referentiel/` ne porte sur M1, M3 ou M8.
- Note: aucun nouvel exemple canonique n'est proposé, la question ayant été classée « sans objet » (SPEC-001 Q4).

## Impacted areas
- front : none.
- back : `Enocean.Core/Communicators/`, `enocean.api.sln`, `Enocean.Console/Enocean.Console.csproj`, `Enocean.Test/Enocean.Test.csproj`.
- tests et démonstrateur : `Enocean.Test/` (`BaseIdRequestTest.cs`, `CommunicatorTest.cs`, `ReferenceBehaviourTest.cs`, `SerialCommunicatorTest.cs`), `Enocean.Console/Program.cs`.
- docs : `CLAUDE.md` (Conventions, casse des chemins), `docs/glossary.md`.

## Écarts implémentation
| AC | Attendu | Constaté | Référence |
|---|---|---|---|
| AC16 | La demande rend le Base ID au plus 1 s après la réponse du module | Décision prise en revue : une réponse qui est la première trame lue après une resynchronisation est remise sans terminer la demande ; celle-ci peut se terminer sans Base ID à 10 s et l'application la renouvelle | `Enocean.Core/Communicators/Communicator.cs:265` |
| AC19 | Module sans réponse valide : la demande se termine sans Base ID | Décision prise en revue : un Base ID fixé à la main pendant la demande la termine aussitôt avec cette valeur, que la réponse reçue ensuite ne remplace pas | `Enocean.Core/Communicators/Communicator.cs:418` |
| communication-radio-R6 | Sans réponse valide en 10 s, ou à l'arrêt, la demande se termine sans Base ID | La règle ne dit pas qu'un Base ID fixé à la main l'emporte et termine la demande en cours avec sa valeur | `Enocean.Core/Communicators/Communicator.cs:418` |
| communication-radio-R1 | Une trame complète dont la somme de contrôle est invalide est rejetée, la réception continue | La somme d'en-tête est vérifiée sans attendre le corps de la trame ; une trame incomplète est abandonnée après 100 ms de silence (comportements de la PR #3 absents de la règle) | `Enocean.Core/Packets/Packet.cs:150`, `Enocean.Core/Communicators/SerialCommunicator.cs:85` |
| communication-radio-R4 | Décodage gardé identique à la référence Python (texte repris par communication-radio-R8) | Les trames trop courtes sont rejetées, dont les trames RPS, 1BS et 4BS de moins de 7 octets de données (comportement de la PR #3 absent de la règle) | `Enocean.Core/Packets/Packet.cs:220` |

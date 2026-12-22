# SPEC-001 — Fiabiliser la bibliothèque sur un socle supporté, sans régression
Status: draft | Source: docs/backlog/SPEC-001-refactoring-fiabilite-dependances.md | Slice: MVP
Domain: communication-radio, profils-equipements

## Problem
Le propriétaire du dépôt ne peut pas compter dans la durée sur la bibliothèque : son socle n'est plus supporté, des dépendances sont vulnérables et 4 bugs graves (H1 à H4 de `.factory/arch-check.md`, déduits du code, non reproduits) menacent la réception, les profils et l'arrêt.

## Scope
In, dans cet ordre, en plusieurs PR courtes :
1. Filet de tests sur les zones non couvertes, contrôle qualité réussi.
2. Passage à .NET 10 LTS, mise à jour des dépendances.
3. Correction de H1 à H4, chacun avec un test qui échoue avant correction ; un bug non reproductible par un test est écarté avec une justification écrite (A10).
4. Refactoring au service de la fiabilité, limité au code touché par ces corrections.

Out :
- Nouvelle interface publique pour de nouveaux usages et nouvelle interface utilisateur.
- Nouveaux profils EnOcean.
- Essai sur matériel.
- Écarts moyens et mineurs sans lien avec les 4 bugs graves (ils restent listés).
- Licence : vérification puis ajout de la licence MIT avec la notice d'origine, dans une tâche séparée (A8).

Unchanged : valeurs décodées, octets des trames construites, réponse d'apprentissage UTE, lecture du Base ID, remise au callback ou à la file de réception, format des résultats de découverte, absence de résultat pour un profil inconnu. L'interface publique peut changer (seul utilisateur : le propriétaire).

## Business rules
- R1 [communication-radio-R1] : une trame complète dont la somme de contrôle (en-tête ou données) est invalide est rejetée ; la réception continue avec les trames suivantes.
- R2 [profils-equipements-R1] : le catalogue des profils EnOcean est disponible quel que soit le répertoire de lancement ; s'il est illisible, l'appelant reçoit une erreur explicite, jamais un résultat vide.
- R3 [profils-equipements-R2] : la découverte de profils donne le même résultat pour tout paquet, quel que soit son rang de création.
- R4 [communication-radio-R2] : même avec des traitements simultanés, chaque paquet envoyé ou reçu est traité exactement une fois, dans l'ordre de dépôt de son émetteur.
- R5 [communication-radio-R3] : une demande d'arrêt met fin à la boucle de traitement, qu'elle arrive avant ou pendant son exécution.
- R6 [communication-radio-R4] : décodage, construction des trames et apprentissage UTE gardent le comportement de la bibliothèque Python de référence.

## UI states
none — bibliothèque sans interface graphique ; la console reste un démonstrateur, sans nouvel écran ni nouvelle commande.

## Validation
none — aucune saisie utilisateur ; les contrôles de trame relèvent de R1.

## API contract
none — aucune API HTTP. Dans les AC, [API] désigne l'interface publique de la bibliothèque, [E2E] la solution entière.

## Authorization
none — bibliothèque locale, sans utilisateurs, rôles ni tenant.

## Data
- Aucune donnée persistée, aucune reprise de données, aucune donnée sensible.
- Catalogue `EEP.xml` : contenu inchangé, lu seulement (un accès en lecture seule suffit, y compris pour deux chargements simultanés).
- Effets de bord inchangés : écriture sur le port série, journaux. Une erreur d'envoi ou de port arrête le communicateur, comme aujourd'hui.

## Acceptance criteria
- AC1 [API] (R1): Given un communicateur avec callback ayant reçu la trame `55 00 0A 07 01 EB A5 00 00 55 08 01 81 B7 44 00 01 FF FF FF FF 2D 00 75` altérée (dernier octet `00`, ou octet `EB` remplacé par `00`) suivie de la même trame intacte, When la réception est analysée, Then l'analyse se termine en moins de 1 s, le callback ayant reçu exactement 1 paquet.
- AC2 [API] (R2): Given un processus lancé depuis un répertoire vide, sans `EEP.xml`, When la trame intacte d'AC1 est décodée avec le profil A5-02-05, Then le résultat contient `TMP` avec la valeur brute 85.
- AC3 [API] (R2): Given un catalogue des profils au contenu tronqué, When un premier décodage est demandé, Then l'appelant reçoit une erreur qui nomme `EEP.xml`, sans résultat de décodage.
- AC4 [API] (R3): Given un premier paquet déjà créé dans le processus, When la découverte RPS, func 0x01, type 0x01 est demandée à un second paquet, Then le résultat est `Switch Buttons  Push Button`.
- AC5 [API] (R4): Given 4 fils qui envoient chacun 2 500 paquets distincts, When la boucle de traitement les retire pendant les envois, Then 10 000 paquets sont retirés, chacun une seule fois, dans l'ordre de dépôt de son fil.
- AC6 [API] (R4): Given 1 000 trames valides analysées sur un fil, When un autre fil consomme la file de réception en même temps, Then il lit 1 000 paquets, chacun une seule fois, sans exception.
- AC7 [API] (R5): Given un communicateur série dont la boucle de traitement tourne avec une liaison simulée, When l'arrêt est demandé depuis un autre fil, Then la boucle se termine en moins de 1 s.
- AC8 [API] (R6): Given la trame intacte d'AC1, When elle est décodée avec le profil A5-02-05, Then `TMP` vaut 26,7 °C à 0,05 près.
- AC9 [API] (R6): Given le profil A5-02-05, `TMP` = 26,6667 et l'émetteur `01:81:B7:44`, When la trame est construite, Then ses octets sont `55 00 0A 07 01 EB A5 00 00 55 08 01 81 B7 44 00 03 FF FF FF FF FF 00 5C`.
- AC10 [API] (R6): Given un communicateur sans callback qui a lu le Base ID `FF:87:CA:00` dans la réponse du module, When il reçoit la demande d'apprentissage UTE `55 00 0D 07 01 FD D4 A0 01 46 00 00 05 D2 05 91 62 C6 00 00 FF FF FF FF 30 00 6C`, Then 1 réponse d'émetteur `FF:87:CA:00` vers `05:91:62:C6` est mise en file d'envoi.
- AC11 [E2E] (NFR1): Given la solution livrée, When on lit le framework cible de chacun des 3 projets, Then les 3 ciblent `net10.0`.
- AC12 [E2E] (NFR2): Given la solution restaurée, When on liste les paquets vulnérables, transitifs inclus, Then 0 paquet est listé.

## Non-functional
- NFR1 : socle .NET 10 LTS pour les 3 projets.
- NFR2 : 0 dépendance vulnérable, directe ou transitive.
- NFR3 : paquets Microsoft en 10.x, autres paquets en dernière version stable à la date de livraison.
- NFR4 : contrôle qualité réussi (`fx gate`), 0 avertissement (base : 8 avertissements de nullabilité, mise en forme en échec).
- NFR5 : 100 % des tests réussis, les 39 actuels et les nouveaux ; non-régression prouvée par tests automatisés seuls, sans matériel.
- NFR6 : échéance de la tranche MVP au 2027-03-31 (validée, A9).

## Assumptions
- A1 (assumed): le catalogue de référence est celui livré avec la bibliothèque ; un `EEP.xml` différent posé dans le répertoire de lancement n'est plus pris en compte — because R2 exige un résultat indépendant du répertoire.
- A2 (assumed): R1 consomme la longueur annoncée par la trame rejetée ; une longueur elle-même corrompue peut encore retarder ou faire perdre les trames suivantes — because la référence Python fait de même ; une resynchronisation plus fine reste hors tranche.
- A3 (assumed): à l'arrêt, les paquets non encore envoyés ne sont pas envoyés ; un second arrêt est sans effet — because comportement actuel.
- A4 (assumed): un test existant peut être retouché pour la mise en forme, la nullabilité ou la montée de l'outil de test, sans changer les valeurs vérifiées — because `CommunicatorTest.cs:118` porte un des 8 avertissements.
- A5 (assumed): un paquet inutilisé peut être retiré au lieu d'être mis à jour — because moins de dépendances à maintenir.
- A6 (assumed): les écarts M1 et M2, voisins de H1 et H4, ne sont corrigés que si R1, R4 ou R5 l'exigent — because hors-scope des écarts sans lien.
- A7 (withdrawn) (assumed): tant que Q3 est sans réponse, un bug non reproductible par un test est écarté avec une justification écrite, l'indicateur 4/4 portant sur les bugs reproduits — because proposition du backlog.
- A8 (confirmed): vérifier puis ajouter la licence MIT avec la notice d'origine, hors de cette spec — Q1
- A9 (confirmed): valider le 2027-03-31 — Q2
- A10 (confirmed): un bug non reproductible est écarté avec une justification écrite, l'indicateur portant sur les bugs reproduits — Q3
- A11 (assumed): les AC liés à un bug écarté restent exigés à la livraison — because ils décrivent le comportement attendu, reproduit ou non.

## Open questions
- Q1: Le dépôt est public et sans fichier de licence, alors que le projet d'origine (`kipe/enocean`) serait sous MIT : quelle licence appliquer, après vérification ? — options : vérifier puis ajouter la licence MIT avec la notice d'origine, hors de cette spec | laisser le dépôt sans licence — recommended : vérifier puis ajouter la licence MIT avec la notice d'origine, hors de cette spec — statut : répondue (A8)
- Q2: L'échéance du 2027-03-31, proposée faute d'échéance dans le brief, est-elle validée ? — options : valider le 2027-03-31 | fixer une autre date — recommended : valider le 2027-03-31 — statut : répondue (A9)
- Q3: Si l'un des bugs H1 à H4 n'est pas reproductible par un test, peut-il être écarté avec une justification écrite ? — options : oui, l'indicateur porte sur les bugs reproduits | non, les 4 bugs doivent être reproduits — recommended : oui, l'indicateur porte sur les bugs reproduits — statut : répondue (A10)
- Q4: Exemple canonique docs/exemples/spec/SPEC-001-fiabilite-dependances.md : le garder comme référence de format des prochaines specs, ou fournir le vôtre (texte ou chemin) ? — options : valider l'exemple proposé | je fournis le mien — recommended : valider l'exemple proposé — statut : sans objet

## Impacted areas
- front : none.
- back : `Enocean.Core/Communicators/`, `Enocean.Core/EEps/`, `Enocean.Core/Packets/Packet.cs`, les 3 `*.csproj`, `enocean.api.sln`.
- tests et démonstrateur : `Enocean.Test/`, `Enocean.Console/`.
- docs : `CLAUDE.md` (Stack, Known red), `docs/glossary.md` (termes des 2 domaines).

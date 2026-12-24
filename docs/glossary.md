# Glossaire fonctionnel — Enocean

Langage commun entre le métier et le code. Il s'alimente petit à petit : chaque spec ou développement qui introduit un terme métier ajoute sa ligne ici, dans la même PR.

Règles :
- Terme métier en français ; identifiant code en anglais, repris tel quel dans le code (classes, endpoints, routes, tables).
- Une section par domaine métier, nommée comme son répertoire `docs/domains/<domaine>/` ; un terme = un sens dans son domaine.
- « Synonymes à éviter » : mots à ne pas employer, ni dans le code ni dans les specs.
- Supprimer la ligne d'exemple dès le premier vrai terme.

## communication-radio

| Terme métier | Définition | Identifiant code | Où dans le code | Synonymes à éviter |
|---|---|---|---|---|
| Trame | Suite d'octets échangée avec le module : octet de synchronisation `55`, en-tête, données, données optionnelles et sommes de contrôle | `Packet` | `Enocean.Core/Packets/Packet.cs` | message |
| Somme de contrôle | CRC8 de l'en-tête ou des données d'une trame ; une valeur invalide fait rejeter la trame | `CRC8` | `Enocean.Core/CRC8.cs` | checksum |
| Base ID | Adresse de base du module, sur 4 octets, utilisée comme émetteur des réponses | `BaseId` | `Enocean.Core/Communicators/Communicator.cs` | adresse du module |
| Demande du Base ID | Interrogation du module pour connaître son Base ID ; elle se termine avec lui, ou sans lui après 10 s ou à l'arrêt | `RequestBaseIdAsync` | `Enocean.Core/Communicators/Communicator.cs` | lecture du Base ID |
| Apprentissage UTE | Demande d'association d'un équipement (Universal Teach-in), à laquelle la bibliothèque répond | `UTETeachInPacket` | `Enocean.Core/Packets/UTETeachInPacket.cs` | appairage |

## profils-equipements

| Terme métier | Définition | Identifiant code | Où dans le code | Synonymes à éviter |
|---|---|---|---|---|
| Profil EEP | Description, identifiée par RORG, func et type, des valeurs portées par les données d'un équipement | `Profile` | `Enocean.Core/EEps/EnoceanModel.cs` | modèle d'équipement |
| Catalogue des profils | Ensemble des profils EEP connus de la bibliothèque, lu depuis `EEP.xml` | `EepCatalog` | `Enocean.Core/EEps/EepCatalog.cs` | liste des télégrammes |

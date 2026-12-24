# Vocabulaire

Termes imposés par l'entreprise et termes proscrits.

Fourni et validé par le métier : l'usine lit ce fichier et n'y ajoute une ligne qu'avec l'accord de l'utilisateur.
ID `GL-001`, jamais renuméroté ni réutilisé. Statut : `validée`, `à valider` ou `retirée` ; seule une règle `validée` peut bloquer.

| ID | Règle | Exemples | Source | Statut |
|---|---|---|---|---|
| GL-001 | Frame: the representation of the encoded data on the physical layer; it includes control and synchronization information for the receiver | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | à valider |
| GL-002 | Subtelegram: the result of a decoding process, in which this control (PRE, SOF, INV and EOF) and synchronization information are removed from the frame | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| GL-003 | RORG/CHOICE: identifies the subtelegram type | 0xA6 → encapsulated telegram (p. 16, § 5.3.2) | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| GL-004 | DATA: the payload of the transmitted subtelegram | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| GL-005 | TXID/SourceID: identifies the transmitter, each having a unique 4 byte identity | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| GL-006 | STATUS: identifies if the subtelegram is transmitted from a repeater and the type of integrity control mechanism used | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| GL-007 | HASH/Checksum: data integrity check value of all the bytes | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| GL-008 | DESTID: destination identity, field of length four bytes | 0xF1F2F3F4 | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 16, § 5.3.2 | validée |
| GL-009 | EEP : EnOcean Equipment Profile, profil qui décrit les caractéristiques techniques d'un équipement. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, titre et « What is it about? » | validée |
| GL-010 | R-ORG : type du télégramme radio. | A5 pour 4BS (figure, où le terme est écrit RORG) | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? » | validée |
| GL-011 | FUNC : fonctionnalité de base du contenu des données. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? » | validée |
| GL-012 | TYPE : caractéristique individuelle d'un équipement particulier. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? » | validée |
| GL-013 | RPS : RePeated Switch. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 2, « Which information will I find there? » | validée |
| GL-014 | 1BS : 1 Byte Communication. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 2, « Which information will I find there? » | validée |
| GL-015 | 4BS : 4 Bytes Communication. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 2, « Which information will I find there? » | validée |
| GL-016 | VLD : Variable Length Data. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 2, « Which information will I find there? » | validée |
| GL-017 | UTE : Universal Teach-in, une des procédures d'apprentissage (teach-in) définies par la spécification EEP. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 2, « Which information will I find there? » | validée |
| GL-018 | Smart Ack : Smart Acknowledgement, une des procédures d'apprentissage (teach-in) définies par la spécification EEP. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 2, « Which information will I find there? » | validée |

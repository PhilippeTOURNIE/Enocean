# Règles de gestion

Calculs, seuils, conditions d'éligibilité et délais.

Fourni et validé par le métier : l'usine lit ce fichier et n'y ajoute une ligne qu'avec l'accord de l'utilisateur.
ID `RG-001`, jamais renuméroté ni réutilisé. Statut : `validée`, `à valider` ou `retirée` ; seule une règle `validée` peut bloquer.

| ID | Règle | Exemples | Source | Statut |
|---|---|---|---|---|
| RG-001 | The data structure of a subtelegram is: RORG 1 byte, DATA 1...X bytes, TXID 4 bytes, STATUS 1 byte, HASH 1 byte | Figure 3, télégramme d'origine : octet 0 = RORG, octet 9 = STATUS, octet 10 = HASH | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2, Figure 1 | validée |
| RG-002 | STATUS: this field is not present in a switch telegram | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | à valider |
| RG-003 | The maximal valid total length for ERP1 telegrams is 21 bytes | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 5, § 2 | validée |
| RG-004 | A complete telegram consists of a maximum of 3 subtelegrams | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 11, § 4.2 | validée |
| RG-005 | If the verification of the intactness of the received subtelegram fails, the subtelegram is ignored | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 13, § 4.3.1 | à valider |
| RG-006 | The attached hash value only serves to detect transmission failures - not protection against malicious intent | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 13, § 4.3.1 | à valider |
| RG-007 | The STATUS byte indicates which hash function is used: 8bit Checksum when STATUS bit 2^7 = 0, 8bit CRC when STATUS bit 2^7 = 1 | STATUS bit 2^7 = 0 → 8bit Checksum ; STATUS bit 2^7 = 1 → 8bit CRC | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 13, § 4.3.1, Table 3 | à valider |
| RG-008 | 8 bit summation hash: the sum of the value of each byte in the subtelegram except the hash value field is evaluated ignoring overflow, i.e. all bits beyond the byte are ignored | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 13, § 4.3.2 | à valider |
| RG-009 | 8 bit CRC hash: starts with the first byte of the subtelegram (RORG) and calculates the remainder of the division (modulo 2) by the generator polynomial x^8 + x^2 + x + 1 of the product x^8 multiplied by that byte; the result is XORed with the next byte and the remainder is calculated again, until the last byte of the subtelegram excluding HASH; the remainder of the final division is used as hash value | à compléter | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 13, § 4.3.3 | à valider |
| RG-010 | The bits 2^0 to 2^3 in the status field byte of each subtelegram shows the number of repeater hops of the telegram | 0000 → Original sender ; 0001 → Subtelegram was repeated 1 time ; 0010 → Subtelegram was repeated 2 times | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 15, § 5.2.3, Table 4 | validée |
| RG-011 | Repeater level bits 1111 in the STATUS byte: Telegram shall not be repeated | 1111 → Telegram shall not be repeated | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 15, § 5.2.3, Table 4 et Table 5 (Level 1) | à valider |
| RG-012 | Received subtelegram status 0011 (Level 2 repeater): subtelegram shall not be repeated | 0011 → Subtelegram will not be repeated! | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 15, § 5.2.3, Table 5 (Level 2) | à valider |
| RG-013 | Encapsulated telegrams are recognized in the telegram type field (RORG) by the value 0xA6 | Figure 3 : octet 0 = 0xA6, octet 1 = RORG | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 16, § 5.3.2 | validée |
| RG-014 | The encapsulated field contains the original telegram that has to be addressed | Figure 3 : après 0xA6 viennent RORG puis DATA | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 16, § 5.3.2 | validée |
| RG-015 | Encapsulated telegram: the field destination identity DESTID of length four bytes is inserted preceding the field TXID, the transmitting identity | DESTID 0xF1F2F3F4 : placé après DATA et avant TXID | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 16, § 5.3.2 | validée |
| RG-016 | Un profil EEP est décrit par trois éléments : R-ORG, FUNC et TYPE. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? » | validée |
| RG-017 | Un profil EEP définit les données utiles (payload) selon le type de télégramme et la fonction de l'équipement. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? » | validée |
| RG-018 | Un télégramme 4BS se compose, dans l'ordre, de : RORG (A5), données DB_3, DB_2, DB_1, DB_0, identifiant émetteur (Sender ID) ID_3, ID_2, ID_1, ID_0, puis statut (Status) sur 1 octet. | RORG d'un télégramme 4BS : A5 | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? », figure 4BS | validée |
| RG-019 | Dans un télégramme 4BS, le compteur de répétitions (Repeater Count, RC) est porté par l'octet de statut, sur 4 bits de poids 2^3 à 2^0. | à compléter | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? », figure 4BS (RC est dessiné sous la moitié droite de l'octet Status) | validée |
| RG-020 | Les données d'un télégramme 4BS font 32 bits ; la position d'un bit (Bit Offset) va de 0 à 31 en partant du bit 7 de DB_3 et en finissant au bit 0 de DB_0. | DB_3 bit 7 → 0 ; DB_3 bit 0 → 7 ; DB_2 bit 7 → 8 ; DB_1 bit 7 → 16 ; DB_0 bit 7 → 24 ; DB_0 bit 0 → 31 | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? », figure 4BS | validée |

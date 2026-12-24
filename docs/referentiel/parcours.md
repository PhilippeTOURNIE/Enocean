# Parcours de référence

Exemples concrets « entrée → résultat attendu ».

Fourni et validé par le métier : l'usine lit ce fichier et n'y ajoute une ligne qu'avec l'accord de l'utilisateur.
ID `PR-001`, jamais renuméroté ni réutilisé. Statut : `validée`, `à valider` ou `retirée` ; seule une règle `validée` peut bloquer.

| ID | Règle | Exemples | Source | Statut |
|---|---|---|---|---|
| PR-001 | Encapsulation of a telegram with destination identity DESTID 0xF1F2F3F4 | RORG, DATA, TXID, STATUS, HASH (octets 0 à 10) → 0xA6, RORG, DATA, DESTID 0xF1F2F3F4, TXID, STATUS, HASH (octets 0 à 15) | EnOcean Radio Protocol 1 V1.2 (2020-11-09), p. 16, § 5.3.2, Figure 3 | validée |
| PR-002 | Température sur 10 bits dans un télégramme 4BS, Offset 14 et BitSize 10 → BitRange DB2.1 ... DB1.0, le bit de position 14 étant le poids fort (MSB, 2^9) et le bit de position 23 le poids faible (LSB, 2^0). | Offset 14, BitSize 10 → DB2.1 ... DB1.0 | factsheet_EEP.pdf (EnOcean Alliance, sans version, PDF du 2020-04-30), p. 1, « What is it about? », figure 4BS, « Example (10 bit temperature) » | validée |

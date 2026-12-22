# Règles métier — profils-equipements

Catalogue des profils EnOcean (EEP) : chargement, recherche et découverte des profils d'équipements.

| ID | Règle | Pourquoi | Exemples | Source | Preuves | Statut |
|---|---|---|---|---|---|---|
| profils-equipements-R1 | Le catalogue des profils est disponible quel que soit le répertoire de lancement ; s'il est illisible, l'appelant reçoit une erreur explicite, jamais un résultat vide. | Un échec masqué fait croire que l'équipement n'envoie aucune valeur. | `lancement depuis un répertoire vide, A5-02-05 → TMP décodé` ; `catalogue tronqué → erreur nommant EEP.xml` | SPEC-001 R2 | — | en vigueur |
| profils-equipements-R2 | La découverte de profils donne le même résultat pour tout paquet, quel que soit son rang de création. | Un équipement inconnu doit pouvoir être identifié à tout moment, pas seulement au premier paquet. | `second paquet, RPS 0x01 0x01 → Switch Buttons  Push Button` ; `RORG UTE absent du catalogue → aucun résultat` | SPEC-001 R3 | — | en vigueur |

# Règles métier — communication-radio

Échange de trames radio EnOcean avec le module : réception, envoi, arrêt et apprentissage.

| ID | Règle | Pourquoi | Exemples | Source | Preuves | Statut |
|---|---|---|---|---|---|---|
| communication-radio-R1 | Une trame complète dont la somme de contrôle (en-tête ou données) est invalide est rejetée ; la réception continue avec les trames suivantes. | Une perturbation radio ou série ne doit pas interrompre la réception. | `trame altérée puis trame intacte → 1 paquet remis` ; `trame au dernier octet 00 au lieu de 75 → rejetée, 0 paquet` | SPEC-001 R1 | — | en vigueur |
| communication-radio-R2 | Même avec des traitements simultanés, chaque paquet envoyé ou reçu est traité exactement une fois, dans l'ordre de dépôt de son émetteur. | Un ordre perdu ou doublé agirait à tort sur un équipement. | `4 fils × 2 500 envois → 10 000 paquets retirés une fois chacun` ; `réponse UTE déposée pendant un envoi → aucune perte, aucun doublon` | SPEC-001 R4 | — | en vigueur |
| communication-radio-R3 | Une demande d'arrêt met fin à la boucle de traitement, qu'elle arrive avant ou pendant son exécution. | L'utilisateur doit pouvoir arrêter la bibliothèque de façon sûre et libérer le port. | `arrêt pendant la boucle → fin en moins de 1 s` ; `arrêt avant le démarrage → 0 paquet envoyé` | SPEC-001 R5 | — | en vigueur |
| communication-radio-R4 | Décodage, construction des trames et apprentissage UTE gardent le comportement de la bibliothèque Python de référence. | La bibliothèque est un portage ; les équipements attendent le même protocole. | `A5-02-05, valeur brute 85 → TMP 26,7 °C` ; `demande UTE sans Base ID connu → aucune réponse` | SPEC-001 R6 | — | en vigueur |

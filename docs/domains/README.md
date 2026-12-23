# Domaines métier — Enocean

Un répertoire par domaine métier : `docs/domains/<domaine>/` (nom en français, kebab-case, sans accents : `facturation`, `stockage`, `gestion-clients`).
Chaque répertoire contient `regles-metier.md`, les règles métier en vigueur du domaine (ID stables `<domaine>-R<n>`, source = spec d'origine).
Les domaines sont créés au fil des specs par `/factory:spec` ; réutiliser un domaine existant avant d'en créer un nouveau.
Les termes de chaque domaine sont définis dans `docs/glossary.md`, section du même nom.

| Domaine | Répertoire | Périmètre |
|---|---|---|
| communication-radio | `docs/domains/communication-radio/` | Trames radio EnOcean : réception, envoi, arrêt, apprentissage |
| profils-equipements | `docs/domains/profils-equipements/` | Catalogue des profils EnOcean (EEP) : chargement, recherche, découverte |

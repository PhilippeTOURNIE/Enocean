# Glossaire fonctionnel — Enocean

Langage commun entre le métier et le code. Il s'alimente petit à petit : chaque spec ou développement qui introduit un terme métier ajoute sa ligne ici, dans la même PR.

Règles :
- Terme métier en français ; identifiant code en anglais, repris tel quel dans le code (classes, endpoints, routes, tables).
- Une section par domaine métier, nommée comme son répertoire `docs/domains/<domaine>/` ; un terme = un sens dans son domaine.
- « Synonymes à éviter » : mots à ne pas employer, ni dans le code ni dans les specs.
- Supprimer la ligne d'exemple dès le premier vrai terme.

## <domaine>

| Terme métier | Définition | Identifiant code | Où dans le code | Synonymes à éviter |
|---|---|---|---|---|
| <Exemple : Devis> | <Proposition chiffrée non engageante, valable 30 jours> | `<Quote>` | `<src/Domain/Quotes/Quote.cs>` | <estimation, `Estimate`> |

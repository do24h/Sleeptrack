# Services

Cette couche héberge la logique applicative réutilisée par plusieurs contrôleurs.

## À y placer

- Le moteur déterministe de calcul du score de sommeil, avec ses règles et ses
  limites documentées dans le cahier des charges.
- Les opérations applicatives réutilisées, par exemple la génération de rapports
  ou la gestion des crédits, lorsqu’elles sortent des contrôleurs.
- Les adaptateurs vers des services externes (courriel, paiement, IA) quand ces
  intégrations seront retenues.

## Conventions

- Garder les contrôleurs responsables du protocole HTTP et déléguer la logique
  métier aux services.
- Injecter les dépendances par constructeur et enregistrer leur durée de vie dans
  `Program.cs`.
- Ne pas faire calculer le score par l’IA; le modèle `SleepScore` prévoit un calcul
  déterministe côté application.
- Ne pas choisir de formule de score ni de fournisseur externe sans validation du
  cahier des charges et de l’équipe.

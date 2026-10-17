# Analyse des besoins — Sleeptrack

**Cours :** Applications Web 3 — 420-G63-RO  
**Projet :** SaaS de suivi du sommeil  
**Professeur :** Mr. Dini Ahamada  
**Client :** Mr. Steve Morisseau — steve@tevnar.com  
**Équipe :** Rose Cirius, Doha Hajji, Amphy Reyes, Yumnah Ahmed

## 1. Contexte et problématique

Sleeptrack est une application Web de suivi du sommeil. L’utilisateur pourra y noter ses nuits et ses habitudes de vie sans avoir besoin de capteur ou de matériel spécialisé. Ces données lui permettront de consulter ses résultats et de suivre leur évolution.

L’application calculera un score de sommeil et un score d’habitudes pour aider l’utilisateur à mieux comprendre ses résultats. Il pourra aussi utiliser des crédits pour obtenir des rapports premium. Des articles publics et une page de matériel avec des liens d’affiliation compléteront le service. Sleeptrack restera un outil de suivi et d’information, sans établir de diagnostic médical.

Cette analyse présente les utilisateurs, les fonctionnalités, les règles métier, les contraintes et les priorités de l’application.

## 2. Objectifs

- Permettre la saisie et la gestion quotidienne du sommeil et des habitudes.
- Calculer un score de sommeil de 0 à 100 à partir de la durée, de la qualité et de la régularité.
- Présenter les scores et tendances sur 7, 30 et 90 jours.
- Actualiser le tableau de bord en temps réel après un changement pertinent.
- Générer des rapports contenant les scores, les tendances et des recommandations, téléchargeables en PDF et envoyables par courriel.
- Gérer les crédits gratuits, les achats et les dépenses en conservant leur historique.
- Offrir une interface en français, en anglais et en espagnol.
- Protéger les données personnelles et préserver la possibilité d’une évolution vers plusieurs instances configurables.

## 3. Acteurs et rôles

Sleeptrack est une application Web qui permet de suivre le sommeil et les habitudes de vie par saisie manuelle. Trois types d’utilisateurs sont prévus.

### Visiteur

- Consulter les pages publiques et les articles.
- Consulter le matériel de sommeil et les liens d’affiliation.
- Accéder à l’inscription et à la connexion.

### Utilisateur authentifié

- Gérer son profil et son compte.
- Saisir, consulter, modifier et supprimer ses données de sommeil et ses habitudes.
- Consulter ses scores et ses tendances.
- Générer, télécharger et envoyer ses rapports par courriel.
- Consulter son solde de crédits, acheter des crédits et consulter son historique.

### Administrateur

- Gérer les utilisateurs.
- Créer, consulter, modifier et supprimer les articles et le matériel affilié.
- Consulter les rapports et les crédits dans un espace protégé par rôle.

## 4. Fonctionnalités requises

### 4.1 Inscription, connexion et profil

L’utilisateur doit pouvoir s’inscrire et se connecter avec son courriel et son mot de passe. À l’inscription, il reçoit 10 crédits gratuits. Son profil contient sa date de naissance, son fuseau horaire, son objectif d’heures de sommeil et son but personnel.

### 4.2 Suivi du sommeil

L’utilisateur doit pouvoir créer, consulter, modifier et supprimer une entrée de sommeil par nuit. L’entrée contient la date, l’heure du coucher, l’heure du lever, le temps d’endormissement, le nombre de réveils, la qualité du sommeil, la sensation de repos et des notes. Les données saisies doivent être validées côté serveur.

### 4.3 Suivi des habitudes

L’utilisateur doit pouvoir gérer une entrée d’habitudes par jour. Elle contient l’heure de la dernière consommation de caféine, le nombre de consommations d’alcool, le temps d’écran avant le coucher, le temps d’exercice, le niveau de stress, la durée des siestes et des notes. La modification et la suppression doivent être possibles, avec validation côté serveur.

### 4.4 Scores, tableau de bord et temps réel

Le tableau de bord doit afficher le dernier Score de Sommeil, le Score d’Habitudes et les tendances sur 7, 30 et 90 jours. Il présente aussi la durée du sommeil et la régularité des heures de coucher et de lever.

Lorsqu’une entrée de sommeil ou d’habitudes change et entraîne un recalcul, SignalR doit transmettre la mise à jour pertinente. Un tableau de bord ouvert doit afficher le nouveau score sans rechargement complet de la page.

### 4.5 Rapports et crédits

L’utilisateur doit pouvoir générer un rapport premium pour une période choisie. Le rapport contient le détail des scores, les tendances et des recommandations. Il doit être disponible en PDF, téléchargeable et envoyable par courriel.

L’application doit permettre l’achat de 30 crédits pour 10 $ US et conserver l’historique des transactions et des commandes.

### 4.6 Articles, matériel affilié et administration

La page publique `/articles` doit proposer des filtres et une page de détail par slug, soit un identifiant lisible dans l’URL. Les articles doivent soutenir l’objectif de référencement du site.

La page `/equipment` doit présenter les produits de sommeil avec leurs liens d’affiliation. L’administrateur doit pouvoir gérer les articles et le matériel dans un espace protégé.

### 4.7 API, React et assistance IA

Après la version MVC/Razor et l’intégration de SignalR, certaines fonctionnalités doivent être accessibles par une API REST documentée avec Swagger/OpenAPI. Certaines interfaces doivent ensuite évoluer vers React. L’architecture API/React doit être sécurisée avec Duende IdentityServer et JWT.

Une API d’IA doit produire un résumé ou une recommandation narrative à partir des résultats déjà calculés.

### 4.8 Langues

L’application doit être disponible en français, en anglais et en espagnol. L’utilisateur doit pouvoir changer facilement la langue. Les libellés, les menus, les messages de validation et les principaux contenus de l’interface doivent être traduits avec les mécanismes de localisation d’ASP.NET Core.

## 5. Règles métier

### Saisie et scores

- Chaque utilisateur peut enregistrer une entrée de sommeil par nuit et une entrée d’habitudes par jour.
- Les notes de qualité du sommeil, de repos et de stress vont de 1 à 10. Les données sont validées côté serveur.
- Le score de sommeil va de 0 à 100 : durée sur 40 points, qualité sur 30 et régularité sur 30.
- La durée réelle correspond au temps entre le coucher et le lever, moins le temps d’endormissement et 5 minutes par réveil.
- La qualité comprend la qualité subjective sur 15 points, l’efficacité sur 10 et la sensation de repos sur 5.
- La régularité est calculée sur les 14 derniers jours : écart-type des heures de coucher sur 15 points et des heures de lever sur 15.
- Le calcul est réalisé en C#. Les mêmes données donnent toujours le même score, sans créer de doublons lors d’un nouveau calcul.
- Le score d’habitudes va de 0 à 100 et reste informatif. L’IA produit seulement des résumés ou des recommandations.

### Crédits

- Chaque inscription donne 10 crédits gratuits.
- Un rapport premium coûte exactement 1 crédit. Sans crédit, sa génération est bloquée.
- L’achat de 30 crédits coûte 10$.
- Chaque transaction conserve son type (attribution gratuite, achat ou dépense), son montant, le solde et sa référence.

## 6. Contraintes

### Technologies et données

- Utiliser MVC/Razor avec EF Core et SQL Server pour la première version, puis intégrer SignalR, Web API/Swagger, React et Duende IdentityServer/JWT.
- Utiliser ASP.NET Core Identity pour les comptes, les rôles et les protections du compte, et intégrer une API d’IA.
- Respecter le modèle de données fourni : User, SleepEntry, HabitEntry, SleepScore, Report, CreditTransaction, Order, Article et Equipment, avec leurs propriétés et relations. User hérite de IdentityUser.
- Prévoir une architecture pouvant évoluer vers plusieurs instances configurables.

### Qualité et maintenance

- Utiliser GitLab pour conserver et suivre les versions du code.
- Mettre en place un pipeline CI/CD pour automatiser les vérifications et le déploiement.
- Viser l’accessibilité WCAG 2.1 AA et réaliser des tests unitaires du calcul des scores ainsi que des tests d’intégration des fonctions critiques.

### Limites de la première version

La première version exclut la synchronisation avec Fitbit, Oura ou Apple Health, l’application mobile native, le diagnostic médical, la détection d’apnée, le fil de partage social et les analyses avancées.

## 7. Sécurité et confidentialité

- Utiliser HTTPS pour protéger les échanges.
- Utiliser ASP.NET Core Identity pour l’authentification et la protection des comptes.
- Appliquer les autorisations par rôle, notamment pour l’espace administrateur.
- Protéger les accès aux données personnelles : un utilisateur doit accéder uniquement à ses propres données; les accès administratifs doivent être encadrés par les permissions prévues.
- Appliquer la protection CSRF lorsque nécessaire.
- Ne conserver aucun secret dans le dépôt.
- Traiter les données de sommeil comme sensibles et prévoir un consentement clair.
- Permettre l’export des données et la suppression du compte.
- Intégrer l’authentification à deux facteurs lorsqu’elle est demandée.
- Sécuriser l’architecture API/React avec Duende IdentityServer et JWT.
- Présenter Sleeptrack comme un outil de suivi et d’information, sans diagnostic médical.

## 8. Exigences prioritaires

Les priorités suivantes indiquent l’ordre de développement prévu. Toutes les fonctionnalités présentées font partie de l’application.

### Priorité élevée — Bases et fonctions principales

- Mettre en place la structure MVC/Razor et la base de données avec EF Core et SQL Server.
- Préparer la localisation en français, en anglais et en espagnol.
- Réaliser les comptes, les profils, les rôles et les protections de sécurité.
- Gérer les entrées de sommeil et d’habitudes avec validation serveur.
- Attribuer les crédits initiaux.
- Calculer les scores et afficher les tendances dans le tableau de bord.
- Intégrer SignalR pour les mises à jour en temps réel.
- Prévoir le consentement, l’export des données et la suppression du compte.

### Priorité moyenne — Fonctions complémentaires

- Générer les rapports premium avec le débit exact d’un crédit.
- Permettre le téléchargement PDF et l’envoi par courriel.
- Gérer les achats et l’historique des crédits et des commandes.
- Réaliser les pages d’articles, le matériel affilié et leur administration.

### Prévues plus tard — Évolutions techniques

- Exposer les fonctionnalités retenues par une API REST documentée.
- Faire évoluer certaines interfaces vers React.
- Intégrer Duende IdentityServer et JWT.
- Ajouter les résumés ou recommandations par IA.
- Finaliser les tests, le pipeline CI/CD et la livraison.

# Sleeptrack

**Application full-stack de suivi du sommeil**, développée en équipe dans le cadre du DEC en Techniques de l’informatique au Cégep de Rosemont. Sleeptrack permet de mieux comprendre ses habitudes de sommeil sans capteur connecté.

## Fonctionnalités

- Journal des nuits et des habitudes quotidiennes.
- Tableau de bord interactif : scores, statistiques et tendances de sommeil.
- Actualisation des scores en temps réel avec SignalR.
- Articles et catalogue d’équipements liés au sommeil.
- Rapports PDF, système de crédits et intégration Stripe.
- Authentification, gestion des rôles et espace administrateur.
- Première version mobile avec React Native et Expo.

> Sleeptrack est un outil informatif, et non un dispositif de diagnostic médical.

## Technologies

| Domaine | Technologies |
| --- | --- |
| Front-end | React, JavaScript/JSX, Razor, Bootstrap |
| Back-end | C#, ASP.NET Core MVC (.NET 10), API REST, Swagger |
| Temps réel | SignalR |
| Données | Entity Framework Core, SQL Server, PostgreSQL |
| Authentification | ASP.NET Core Identity, Duende IdentityServer, JWT |
| Mobile | React Native, Expo |
| Qualité et déploiement | xUnit, GitLab CI/CD, Docker Compose |

## Mes contributions — Doha Hajji

- **React et API REST :** développement du tableau de bord interactif et de la saisie des nuits, avec récupération et enregistrement des données via l’API (ticket #158).
- **SignalR :** intégration de la mise à jour des scores de sommeil en temps réel (ticket #156).
- **Tests d’intégration :** validation des parcours d’inscription, de saisie des nuits et de gestion des crédits, notamment le refus de générer un rapport sans crédit (ticket #164).
- **Travail en équipe :** collaboration avec GitLab, branches, revues de code et intégration des fonctionnalités.

## Aperçu de la conception

Maquettes du projet utilisées pour concevoir l’interface.

**Tableau de bord**

![Maquette du tableau de bord Sleeptrack](documentation/maquette/Users/mode_clair/1_tableau_de_bord.png)

**Saisie d’une nuit**

![Maquette du formulaire de saisie d’une nuit](documentation/maquette/Users/mode_clair/2_saisie_nuit_formulaire.png)

## Structure du projet

- [`Sleeptrack_SaaS`](Sleeptrack/Sleeptrack_SaaS) : application ASP.NET Core et API.
- [`ClientReact`](Sleeptrack/ClientReact) : composants React du tableau de bord et de la saisie des nuits.
- [`Sleeptrack_Mobile`](Sleeptrack/Sleeptrack_Mobile) : application mobile React Native.
- [`Sleeptrack_Tests`](Sleeptrack/Sleeptrack_Tests) : tests automatisés.
- [`documentation`](documentation) : analyse, architecture et maquettes.


## Lancer l’application avec Docker et PostgreSQL

Docker Compose démarre PostgreSQL 15 et Sleeptrack, construit l’image depuis le `Dockerfile` à la racine et applique les migrations PostgreSQL au premier lancement. Les données PostgreSQL, les clés d’authentification et les photos sont conservées dans des volumes Docker.

Depuis la racine du dépôt :

```powershell
Copy-Item .env.example .env
```

Modifie `.env` : choisis un mot de passe PostgreSQL fort et configure `IdentityServer__Authority`. Pour un déploiement Internet, cette valeur doit être l’adresse HTTPS publique de Sleeptrack. Ajoute `Admin__Email` et `Admin__Password` si un compte administrateur initial est souhaité. Garde `.env` privé; il contient des secrets.

Démarre l’application :

```powershell
docker compose -f Sleeptrack/Sleeptrack_SaaS/compose.yaml up --build
```

Puis ouvre [http://localhost:8080](http://localhost:8080). Pour arrêter :

```powershell
docker compose -f Sleeptrack/Sleeptrack_SaaS/compose.yaml down
```

`down` conserve les volumes de données. `down -v` les supprime définitivement.

## Base locale Windows

Le mode par défaut reste SQL Server. Les paramètres locaux existants et la base `SleeptrackDb` ne sont pas migrés ni modifiés par la configuration Docker. Le mode PostgreSQL utilise son contexte EF et ses migrations dédiées dans `Sleeptrack/Sleeptrack_SaaS/Migrations/PostgreSql`.

## Déploiement public

Compose fournit les conteneurs et leur configuration, mais ne publie pas le site à lui seul. Il faut un serveur ou un hébergeur prenant en charge Docker, un nom de domaine, HTTPS et des variables secrètes configurées sur l’hébergeur.

## Démo hébergée sur Vercel

Le dépôt contient un `Dockerfile` à sa racine, compatible avec le déploiement des conteneurs ASP.NET Core sur Vercel. Dans Vercel, sélectionne la racine du dépôt comme répertoire du projet. Le conteneur écoute sur `PORT=8080`.

Vercel exécute le conteneur de l’application; il ne lance pas le service PostgreSQL défini dans `compose.yaml`. Fournis une base PostgreSQL 15+ accessible depuis Vercel, puis configure dans les variables d’environnement du projet :

- `Database__Provider=PostgreSQL`
- `ConnectionStrings__PostgreSql` avec la chaîne privée fournie par l’hébergeur PostgreSQL
- `Database__ApplyMigrations=true` pour la démo initiale
- `IdentityServer__Authority` avec l’URL HTTPS attribuée par Vercel
- `PORT=8080`
- `Admin__Email` et `Admin__Password` pour créer l’administrateur de démonstration

Utilise uniquement des comptes et données fictifs pour la présentation. Les fichiers des photos et les clés de protection écrits sur le disque du conteneur ne constituent pas un stockage persistant sur Vercel. Pour cette démo, évite de téléverser des images en direct; une relance du conteneur peut aussi invalider les sessions et nécessiter une nouvelle connexion. Une mise en production demanderait un stockage persistant pour ces éléments et le déplacement de la suppression planifiée vers un service de tâches adapté.

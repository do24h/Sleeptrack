# Sleeptrack SaaS

Application web de suivi du sommeil développée avec ASP.NET Core MVC et Razor.
Le cahier des charges prévoit une évolution par phases vers SignalR, une API REST,
React, l’authentification par jetons, puis les fonctions avancées et la livraison.

## Prérequis

- .NET SDK 10
- Visual Studio ou un éditeur compatible avec ASP.NET Core

## Démarrer en local

Depuis la racine du dépôt, qui contient `Sleeptrack.slnx` :

```powershell
dotnet run --project Sleeptrack/Sleeptrack_SaaS/Sleeptrack_SaaS.csproj
```

Les profils de développement sont définis dans
`Sleeptrack/Sleeptrack_SaaS/Properties/launchSettings.json`.

## Créer la base de données et appliquer les migrations

L'application n'applique pas automatiquement les migrations au démarrage. Une
base vide doit être créée à partir des migrations EF Core avant la première
utilisation. Sous Windows avec SQL Server LocalDB, configurez une base locale
avec les secrets .NET (depuis le dossier `Sleeptrack/Sleeptrack_SaaS`) :

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=SleeptrackDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

Depuis la racine du dépôt, appliquez ensuite toutes les migrations :

```powershell
dotnet ef database update --project Sleeptrack/Sleeptrack_SaaS/Sleeptrack_SaaS.csproj --startup-project Sleeptrack/Sleeptrack_SaaS/Sleeptrack_SaaS.csproj --context AppDbContext
```

Pour vérifier le parcours sur une base neuve, remplacez temporairement
`SleeptrackDb` par un nom de base qui n'existe pas encore, appliquez la même
commande, puis démarrez l'application avec cette chaîne de connexion. EF Core
doit créer le schéma et enregistrer les migrations appliquées dans
`__EFMigrationsHistory`. La commande `dotnet ef database update` peut être
relancée sans recréer les migrations déjà appliquées.

Si `dotnet ef` n'est pas disponible, installez l'outil correspondant au SDK
utilisé par le projet :

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
```

## Modifier les composants React

Les sources JSX du tableau de bord et de la saisie des nuits se trouvent dans le dossier Sleeptrack/ClientReact. Depuis la racine du dépôt, avec Node.js et npm installés :

```bash
cd Sleeptrack/ClientReact
npm ci
npm run build
```

Sauvegardez aussi dans Git les deux scripts générés dans Sleeptrack_SaaS/wwwroot/js. Les vues Razor chargent ces scripts et le lancement habituel de .NET peut utiliser directement les fichiers générés.

## Organisation

- `Areas/Public` : pages publiques et compte utilisateur
- `Areas/Member` : pages de l’espace membre
- `Areas/Admin` : pages d’administration
- `Data` : contexte de données et initialisation des rôles
- `Models/Entities` : entités persistées
- `Models/ViewModels` : modèles transmis aux vues, dont les données de prévisualisation
- `Views` et `wwwroot` : vues partagées, styles, scripts et ressources statiques
- `Controllers/Api`, `Hubs`, `Services` : API, temps réel et logique métier

## API et authentification par jeton

Les pages MVC gardent la connexion ASP.NET Identity existante. L’API et les appels
du tableau de bord React utilisent des jetons JWT émis par Duende IdentityServer,
avec Authorization Code + PKCE. Le client React est public et ne contient aucun
secret. Swagger propose le même flux avec le bouton « Authorize ».

En développement, l’autorité est `https://localhost:7036` dans
`appsettings.Development.json`. Pour un autre environnement, définissez la variable
`IdentityServer__Authority` avec l’origine HTTPS publique de l’application. Les
clients, scopes et ressources sont configurés dans `Security/IdentityServerConfiguration.cs`;
les comptes restent dans la base Identity existante. Duende est utilisé ici pour le
développement et les essais; une licence et un stockage durable des clés de signature
sont nécessaires avant une mise en production.

## État à connaître

Les écrans de crédits contiennent encore un parcours de paiement simulé et plusieurs
pages utilisent `PreviewData`. La configuration effective du fournisseur de base de
données et des services Identity doit être finalisée avant d’utiliser les parcours
qui dépendent de la persistance et de l’authentification.

Ne placez aucun mot de passe, clé d’API ou secret de déploiement dans les fichiers
`appsettings*.json` suivis par Git. Utilisez les secrets .NET en développement et
les variables sécurisées de l’environnement de déploiement.

## Fichiers de référence

Le README général de l’équipe et les documents du projet se trouvent à la racine du
dépôt et dans le dossier `documentation`.

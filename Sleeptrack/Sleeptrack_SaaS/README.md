# Sleeptrack SaaS

Application web de suivi du sommeil développée avec ASP.NET Core MVC et Razor.
Le cahier des charges prévoit une évolution par phases vers SignalR, une API REST,
React, l’authentification par jetons, puis les fonctions avancées et la livraison.

## Prérequis

- .NET SDK 10
- Visual Studio ou un éditeur compatible avec ASP.NET Core

## Démarrer en local

Depuis le dossier contenant `Sleeptrack.slnx` :

```powershell
dotnet run --project Sleeptrack/Sleeptrack_SaaS/Sleeptrack_SaaS.csproj
```

Les profils de développement sont définis dans
`Sleeptrack/Sleeptrack_SaaS/Properties/launchSettings.json`.

## Organisation

- `Areas/Public` : pages publiques et compte utilisateur
- `Areas/Member` : pages de l’espace membre
- `Areas/Admin` : pages d’administration
- `Data` : contexte de données et initialisation des rôles
- `Models/Entities` : entités persistées
- `Models/ViewModels` : modèles transmis aux vues, dont les données de prévisualisation
- `Views` et `wwwroot` : vues partagées, styles, scripts et ressources statiques
- `Controllers/Api`, `Hubs`, `Services` : emplacements prévus pour les phases suivantes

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

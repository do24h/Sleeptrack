# Sleeptrack

SaaS de suivi du sommeil : saisie manuelle du sommeil et des habitudes, Score de Sommeil (0-100), tableau de bord en temps réel, rapports premium PDF/courriel avec système de crédits.

Projet de session — Applications Web 3.

## Architecture

L'application évolue en phases : **MVC/Razor → SignalR → Web API/Swagger → React → IdentityServer/JWT**, avec l'intégration de l'IA et du CI/CD. La même couche de services métier est réutilisée à chaque étape.

### 1. Première version : MVC / Razor / EF Core / SQL Server (phases 2 à 5)

```
    ┌───────────────────────────────────────────────────────────────┐
    │ Navigateur                                                    │
    │ Vues Razor + Chart.js + client SignalR                        │
    └────────┬──────────────────────────────────────────────┬───────┘
             │                                              ▲
             │ HTTPS (HTML)                                 │ WebSocket
             │ cookie Identity                              │ (SignalR)
┌────────────┼──────────────────────────────────────────────┼────────────┐
│            │ ASP.NET Core MVC (application web)           │            │
│            ▼                                              │            │
│  ┌──────────────────┐   ┌───────────────────┐   ┌─────────┴────────┐   │
│  │ Controllers      │   │ Services métier   │   │ DashboardHub     │   │
│  │ + vues Razor     │──▶│ ScoringEngine     │──▶│ (SignalR)        │   │
│  │ Sleep / Habit    │   │ CreditService     │   └──────────────────┘   │
│  │ Dashboard / Admin│   │ ReportService (*) │                          │
│  └─────────┬────────┘   └─────────┬─────────┘                          │
│            ▼                      ▼                                    │
│  ┌──────────────────┐   ┌───────────────────┐   ┌──────────────────┐   │
│  │ Identity         │   │ AppDbContext      │   │ Localisation     │   │
│  │ Rôles / 2FA      │   │ EF Core / LINQ    │   │ FR / EN / ES     │   │
│  │ Profil           │   │ Migrations        │   │ (.resx)          │   │
│  └──────────────────┘   └─────────┬─────────┘   └──────────────────┘   │
│                                   │                                    │
└───────────────────────────────────┬────────────────────────────────────┘
                                    │ EF Core
                                    ▼
                        ┌─────────────────────────┐
                        │ SQL Server              │
                        │ SleepTrackDb            │
                        └─────────────────────────┘

(*) ReportService en version simplifiée dans cette première version :
    agrégation, recommandations par règles et affichage HTML du rapport.
    Le PDF (QuestPDF), le courriel (MailKit) et le résumé IA arrivent en phase 9.
```

- **Front** : vues Razor rendues côté serveur, Chart.js pour les graphiques, client SignalR pour le tableau de bord.
- **Back** : ASP.NET Core MVC, avec les Controllers qui délèguent la logique aux Services.
- **Scoring** : `ScoringEngine` en C#, déterministe et idempotent (Durée 40 + Qualité 30 + Régularité 30). L'IA ne calcule jamais le score.
- **Temps réel** : quand une `SleepEntry` ou une `HabitEntry` change, les scores touchés sont recalculés puis `DashboardHub` pousse les nouveaux scores au tableau de bord ouvert.
- **DB** : SQL Server via EF Core (migrations, LINQ, CRUD), base `SleepTrackDb`.
- **Auth** : ASP.NET Core Identity (cookie), rôles Visiteur / Utilisateur / Administrateur, 10 crédits gratuits à l'inscription.
- **i18n** : localisation ASP.NET Core (fichiers `.resx`) en FR / EN / ES.
- **Validation** : toutes les plages de valeurs sont validées côté serveur, dans la couche Services (donc partagées entre MVC et, plus tard, l'API). Les bornes exactes sont dans la conception métier, section 1.1.

### 2. Évolution prévue, phase par phase

| Phase | Ajout                                                                      | Effet sur l'architecture                                                                   |
| ----- | -------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------ |
| 2     | Fondation MVC/Razor, EF Core, SQL Server, localisation                     | Monolithe MVC + base SQL Server                                                            |
| 3     | Identity, profil, rôles, crédits initiaux                                  | Cookie d'authentification, tables Identity, clés Data Protection persistées                |
| 4     | Scoring, tableau de bord, tendances, rapports (agrégation, affichage HTML) | Couche Services (logique métier en C#), `ReportService` simplifié, sans PDF ni courriel    |
| 5     | SignalR                                                                    | `DashboardHub` : mise à jour du score sans rechargement                                    |
| 6     | Web API + Swagger/OpenAPI                                                  | Contrôleurs API qui réutilisent les mêmes Services                                         |
| 7     | React                                                                      | SPA qui consomme l'API (Razor reste pour les pages publiques et l'admin), politique CORS   |
| 8     | Duende IdentityServer + JWT                                                | Authentification par jetons pour l'API et React, clés Data Protection partagées            |
| 9     | IA, QuestPDF, MailKit, Stripe, articles, equipment, PostgreSQL/SiteConfig  | Services externes (PDF, courriel, IA, paiement), volume de PDF, contenu public, base cible |
| 10    | Tests, CI/CD, Docker                                                       | Pipeline GitLab / Azure DevOps, déploiement                                                |

### 3. Architecture cible (phases 6 à 9)

```
┌──────────────────────┐                        ┌─────────────────────────┐
│ React (SPA)          │  HTTPS / JSON + JWT    │ ASP.NET Core Web API    │
│ Tableau de bord      │ ──────────────────────▶│ Swagger / OpenAPI       │
│ Composants UI        │ ◀──────────────────────│ Razor : public + admin  │
└──────────┬───────────┘  SignalR (WS)          │ Hub SignalR             │
           │ login OIDC                         │ POST /webhooks/stripe   │
           ▼                                    │ Services métier :       │
┌──────────────────────┐  validation des JWT    │   ScoringEngine         │
│ Duende IdentityServer│ ──────────────────────▶│   Crédits, Rapports     │
│ Emission des JWT     │                        │   IA, Courriel, Stripe  │
└──────────────────────┘                        └─┬──┴────────────┬───────┘
                                                  │  ▲            │
                                    appels HTTPS  │  │ webhook    │ EF Core
                                                  │  │ Stripe     │
                                                  ▼  │            ▼
                                  ┌────────────────────┐  ┌──────────────────┐
                                  │ API d'IA (résumé)  │  │ SQL Server       │
                                  │ Stripe (paiement)  │  │ -> PostgreSQL 15+│
                                  │ SMTP via MailKit   │  └──────────────────┘
                                  └────────────────────┘
```

- **Front** : React pour le tableau de bord, Razor conservé pour les pages publiques (`/articles`, `/equipment`) et l'espace admin.
- **API** : ASP.NET Core Web API documentée avec Swagger/OpenAPI, protégée par JWT.
- **Sécurité** : Duende IdentityServer émet les JWT, l'API les valide.
  - **Migration de l'authentification (phase 8)** : ASP.NET Core Identity reste le magasin des utilisateurs (mêmes tables, mêmes rôles, 2FA). Duende IdentityServer s'appuie dessus pour authentifier et émettre les jetons (flux Authorization Code + PKCE pour React). Les pages Razor publiques et l'espace admin gardent le cookie Identity ; l'API et React utilisent les JWT. Aucune migration de données d'utilisateurs n'est nécessaire.
  - **SignalR avec JWT** : le navigateur ne peut pas envoyer d'en-tête `Authorization` sur une connexion WebSocket. Le client React fournit le jeton avec `accessTokenFactory` (transmis en paramètre `access_token`), et le serveur le lit dans l'événement `OnMessageReceived` de `JwtBearerEvents` pour les chemins du hub. Le hub reste `[Authorize]` et l'identifiant utilisateur (donc le groupe `user-{userId}`) vient toujours du jeton, jamais d'un paramètre client. Comme le jeton voyage dans l'URL, la journalisation (serveur et proxy) ne doit jamais enregistrer la chaîne de requête des chemins du hub.
  - **CORS (React, SignalR, IdentityServer)** : dès que React est servi depuis une origine différente de l'API (autre domaine, sous-domaine ou port), le navigateur impose CORS. Règles :
    - une politique nommée (ex. `ReactClient`) avec la liste **exacte** des origines autorisées, lue dans la configuration (`Cors:AllowedOrigins`, variable d'environnement en production). Jamais `*` ;
    - `AllowCredentials()` est obligatoire pour la négociation SignalR. Il est incompatible avec `*`, ce qui impose la liste d'origines explicite ;
    - méthodes et en-têtes limités à ce dont React a besoin (`GET`, `POST`, `PUT`, `DELETE`, `Authorization`, `Content-Type`, en-têtes SignalR) ;
    - la politique s'applique aux contrôleurs API **et** au point d'entrée du hub (`MapHub(...).RequireCors("ReactClient")`) ;
    - le middleware CORS est placé avant l'authentification et l'autorisation ;
    - pour Duende IdentityServer, les origines autorisées sont déclarées par client (`AllowedCorsOrigins` du client React), sinon les appels au point de terminaison de jeton depuis le navigateur échouent ;
    - le webhook Stripe n'est pas concerné (appel serveur à serveur, protégé par la signature) ;
    - pendant le développement, l'origine du serveur de développement React (ex. `http://localhost:5173`) est ajoutée seulement dans `appsettings.Development.json`.
  - **Data Protection (clés de protection ASP.NET Core)** : Identity et MVC s'en servent pour les cookies d'authentification, les jetons anti-CSRF et les jetons de confirmation de courriel, de réinitialisation du mot de passe et de 2FA. Par défaut, les clés sont créées dans le conteneur : à chaque redéploiement elles disparaissent, ce qui déconnecte tout le monde et invalide les liens de courriel déjà envoyés. Règles :
    - le trousseau de clés est **persisté** hors du conteneur (volume Docker dédié ou table en base via `PersistKeysToDbContext`) ;
    - `SetApplicationName("Sleeptrack")` identique pour toutes les applications qui doivent lire les mêmes jetons ;
    - à partir de la phase 8, le conteneur Sleeptrack et le conteneur IdentityServer **partagent le même trousseau et le même nom d'application**, parce qu'un lien de réinitialisation ou un jeton 2FA créé par l'un doit pouvoir être lu par l'autre ;
    - le trousseau est un secret : il n'est jamais dans le dépôt ni dans l'image, et le volume est sauvegardé. En production, on peut en plus chiffrer les clés au repos avec un certificat (`ProtectKeysWithCertificate`) ;
    - une nouvelle instance (SiteConfig + base) a son propre trousseau.
- **Services externes** : API d'IA (résumé narratif seulement), SMTP via MailKit, QuestPDF pour les PDF, et Stripe (30 crédits pour 10 $ US) dans les deux sens : appel sortant pour créer la session Checkout (limitée au paiement par carte), et **webhook entrant** `POST /webhooks/stripe`. Le webhook est public, authentifié par la **signature Stripe** (pas par JWT), exempté du CSRF, et c'est lui seul qui accorde les crédits (voir conception métier, section 7). Il traite trois événements :
  - `checkout.session.completed` : les crédits sont accordés seulement si `payment_status` vaut `paid` ;
  - `checkout.session.expired` : commande annulée, aucun crédit ;
  - `checkout.session.async_payment_failed` : commande en échec, aucun crédit.
- **Base de données** : SQL Server, avec évolution possible vers PostgreSQL 15+. Les index uniques filtrés prévus dans la conception métier (sections 6.2 et 7) existent dans les deux moteurs (index filtrés sur SQL Server, index partiels sur PostgreSQL). La syntaxe du filtre diffère (`[Type] = ...` sur SQL Server, `"Type" = ...` sur PostgreSQL) : les migrations doivent être régénérées et testées après le changement de moteur.
- **Configuration** : `appsettings.json` + SiteConfig JSON, secrets par variables d'environnement, déploiement Docker.
- **Stockage des PDF** : les PDF de rapports ne sont ni dans le dépôt ni dans l'image Docker. Ils sont écrits sur un volume monté (voir section 5) dans le dossier configuré par `Storage:ReportsPath`. `Report.PdfPath` contient un chemin **relatif** à ce dossier, de la forme `{userId}/{guid}.pdf`. Le nom du fichier est un GUID : il ne dépend pas de `Report.Id`, qui n'existe pas encore au moment de la génération du PDF (conception métier, section 8).
- **Évolution multi-instances** : le cahier vise un moteur pouvant servir plusieurs instances pilotées par configuration. Aucun nom de marque, barème, langue par défaut, fuseau par défaut, origine CORS ou lien d'affiliation n'est codé en dur : tout passe par SiteConfig (JSON) ou la configuration. Une nouvelle instance = un nouveau fichier de configuration + une nouvelle base (+ son volume de PDF et son trousseau de clés), sans changer le code.
- **Extensions au modèle client** : elles ne remplacent ni ne suppriment aucune donnée du client, et seront présentées au client et documentées dans le backlog (voir conception métier, section 14, point 9) :
  - une table `AuditLog` (journal des accès administrateur, conception métier section 10) ;
  - sur `User` : `PreferredLanguage` (section 12) ainsi que le consentement au traitement des données, oui/non et date (section 11) ;
  - sur `Article` : `Language` (section 12) ;
  - sur `SleepScore` : `HabitScore` accepte la valeur `null` quand il n'existe aucune `HabitEntry` pour la date (section 3) ;
  - des index uniques filtrés sur `CreditTransaction` et `Order` (sections 6.2 et 7), qui ne changent aucune donnée ;
  - un compte système « utilisateur supprimé » (créé par seed de migration avec un identifiant fixe, verrouillé en permanence) qui reçoit les `CreditTransaction` et `Order` anonymisés lors d'une suppression de compte (section 11.3).

### 4. Qualité, sécurité et accessibilité

Exigences du cahier (section 8), appliquées dès la première version.

| Sujet                  | Mesure                                                                                                                                                                                                                                                                                                                                          |
| ---------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| HTTPS                  | Redirection HTTP vers HTTPS, HSTS en production, cookies d'authentification `Secure`, `HttpOnly` et `SameSite`. Derrière un proxy inverse, `ForwardedHeaders` est configuré pour que l'application voie le vrai schéma (HTTPS) et la vraie adresse IP du client                                                                                 |
| CSRF                   | Jeton anti-contrefaçon (`ValidateAntiForgeryToken`) sur toutes les actions MVC qui modifient des données. Exception documentée : le webhook Stripe, protégé par la signature Stripe                                                                                                                                                             |
| CORS                   | Politique à liste d'origines explicite, avec credentials, pour React et SignalR (voir section 3). Aucune origine générique                                                                                                                                                                                                                      |
| Mots de passe          | Politique de mot de passe d'Identity : 10 caractères minimum, avec majuscule, minuscule et chiffre. Confirmation du courriel à l'inscription                                                                                                                                                                                                    |
| Protection des comptes | Verrouillage après 5 échecs de connexion pour 15 minutes (lockout d'Identity), 2FA disponible, réinitialisation du mot de passe par courriel                                                                                                                                                                                                    |
| Clés de protection     | Trousseau Data Protection persisté hors du conteneur et partagé entre Sleeptrack et IdentityServer (voir section 3)                                                                                                                                                                                                                             |
| Autorisation           | Rôles `User` et `Administrator`, `[Authorize]` sur tous les contrôleurs privés. Chaque requête filtre par `UserId` du compte connecté : un utilisateur n'accède jamais aux données d'un autre                                                                                                                                                   |
| Secrets                | Aucun secret dans le dépôt : clés Stripe, SMTP, IA et chaîne de connexion passent par les variables d'environnement (jamais dans `appsettings.json`)                                                                                                                                                                                            |
| Validation             | Validation serveur de toutes les plages (notes, réveils, heures, profil), avec les bornes de la conception métier (section 1.1). La validation client n'est qu'un confort                                                                                                                                                                       |
| Limitation d'abus      | Limite de débit (`AddRateLimiter`) sur la connexion, l'inscription, l'achat de crédits et la génération de rapports (limite par minute et par jour, une génération à la fois par utilisateur, plage maximale). Valeurs dans la configuration, détail dans la conception métier (section 8.3). Dépassement : réponse 429 avec message localisé   |
| Journalisation         | Journal applicatif sans donnée de sommeil ni courriel, et sans chaîne de requête pour les chemins du hub (jeton `access_token`). `AuditLog` pour les accès administrateur                                                                                                                                                                       |
| Accessibilité          | Cible WCAG 2.1 AA : HTML sémantique, étiquettes (`label`) liées à chaque champ, contraste suffisant, navigation au clavier, focus visible, messages d'erreur liés aux champs (`aria-describedby`), alternative textuelle pour les graphiques Chart.js (tableau de données équivalent), mise à jour du score annoncée par une région `aria-live` |
| Tests                  | Tests unitaires du scoring, tests d'intégration des parcours critiques (voir conception métier, section 13)                                                                                                                                                                                                                                     |

### 5. Livraison : CI/CD et Docker (phase 10)

```
┌──────────────┐  push / MR   ┌─────────────────────────────────────────┐
│ Développeurs │ ───────────▶ │ GitLab (ou Azure DevOps)                │
│ (branches,   │              │ Pipeline CI/CD :                        │
│ Merge Req.)  │              │  1. build + restauration                │
└──────────────┘              │  2. tests unitaires (scoring)           │
                              │     + tests d'intégration               │
                              │  3. build de l'image Docker             │
                              │  4. déploiement                         │
                              └───────────────────┬─────────────────────┘
                                                  │ image Docker
                                                  ▼
                       ┌──────────────────────────────────────────────┐
                       │ Environnement de déploiement                 │
                       │  proxy inverse (HTTPS, en-têtes forwarded)   │
                       │  conteneur Sleeptrack (API + Razor + Hub)    │
                       │  conteneur IdentityServer                    │
                       │  base SQL Server -> PostgreSQL               │
                       │  volumes : PDF + clés Data Protection        │
                       │  config : appsettings.json + SiteConfig JSON │
                       │  secrets : variables d'environnement         │
                       └──────────────────────────────────────────────┘
```

- Le pipeline échoue si un test échoue : le déploiement n'a lieu que sur une version qui passe les tests du scoring et des fonctions critiques.
- Aucun secret dans le dépôt : clés Stripe, SMTP, IA et chaîne de connexion sont injectées par les variables d'environnement du pipeline et des conteneurs.
- Une nouvelle instance = un nouveau fichier SiteConfig + une nouvelle base, déployés avec la même image.
- **Volumes Docker** : deux volumes nommés, montés dans le conteneur Sleeptrack.
  - `sleeptrack-reports` monté sur le dossier des PDF (`Storage:ReportsPath`, ex. `/app/data/reports`). Les PDF ne sont jamais servis comme fichiers statiques : le téléchargement passe par un contrôleur qui vérifie que le rapport appartient à l'utilisateur connecté, puis lit le fichier. Le chemin lu est toujours reconstruit à partir de `PdfPath` relatif et vérifié (le chemin final doit rester dans le dossier des rapports, pour éviter toute traversée de répertoire).
  - `sleeptrack-keys` monté sur le dossier du trousseau Data Protection (ex. `/app/data/keys`), partagé avec le conteneur IdentityServer à partir de la phase 8 (ou remplacé par un trousseau en base).
  - Les deux volumes sont sauvegardés avec la base. Sans sauvegarde du volume des PDF, les chemins `PdfPath` pointeraient vers des fichiers perdus : l'application doit alors régénérer le PDF à partir de `ScoresJson` et `RecommendationsJson` (section 8 de la conception métier).
  - Le conteneur tourne avec un utilisateur non administrateur qui a le droit d'écrire seulement dans ces dossiers.
- **Image Docker** : les fuseaux et les cultures sont indispensables (fuseau de l'utilisateur, FR/EN/ES). Sur une image Debian, `tzdata` est normalement présent ; sur une image Alpine il faut installer `tzdata` et `icu-libs` et désactiver le mode de globalisation invariante (`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`), sinon `TimeZoneInfo.FindSystemTimeZoneById` et les cultures `fr`/`es` échouent. Un test d'intégration vérifie la résolution d'un identifiant IANA dans le conteneur.
- **Proxy inverse** : il termine le HTTPS, transmet `X-Forwarded-For` et `X-Forwarded-Proto`, et l'application les lit avec `ForwardedHeaders`. Sans cela, la limite de débit par adresse IP s'applique au proxy lui-même et les cookies `Secure` posent problème.
- **Une instance de l'application par déploiement** : SignalR n'a pas besoin de « backplane ». Si l'application était un jour répliquée sur plusieurs conteneurs, il faudrait ajouter un backplane (ex. Redis) et un verrou de génération de rapport partagé.

## Structure du projet (suggestion)

```
Sleeptrack/
├── Controllers/        # MVC (Sleep, Habit, Dashboard, Report, Admin...) puis API
├── Views/              # Razor
├── Models/             # Entités + ViewModels
├── Data/               # DbContext, migrations
├── Services/           # ScoringEngine, ReportService, CreditService...
├── Hubs/               # SignalR (DashboardHub)
├── Resources/          # Fichiers .resx FR / EN / ES
└── Sleeptrack.Tests/   # Tests unitaires (scoring) et d'intégration
```

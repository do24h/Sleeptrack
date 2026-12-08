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
│  │ Rôles / 2FA      │   │ EF Core / LINQ    │   │ 9 langues        │   │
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
- **i18n** : localisation ASP.NET Core (fichiers `.resx`). Neuf langues livrées —
  français, anglais, espagnol, arabe, japonais, chinois, hindi, ourdou et créole
  haïtien — proposées sous forme de cultures régionales (`fr-CA`, `en-CA`,
  `en-US`, `es-ES`, `ar-MA`, `ja-JP`, `zh-CN`, `hi-IN`, `ur-PK`, `ht-HT`). Les
  fichiers `SharedResource.*.resx` sont à la racine du projet et sont lus par
  `IStringLocalizer<SharedResource>`. L'arabe et l'ourdou entraînent `dir="rtl"`.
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
- **Services externes** : API d'IA (résumé narratif seulement), SMTP via MailKit, QuestPDF pour les PDF, et Stripe (paquet de 30 crédits, à un prix propre à chaque devise — voir `Models/Currencies.cs`) dans les deux sens : appel sortant pour créer la session Checkout (limitée au paiement par carte), et **webhook entrant** `POST /webhooks/stripe`. Le webhook est public, authentifié par la **signature Stripe** (pas par JWT), exempté du CSRF, et c'est lui seul qui accorde les crédits (voir conception métier, section 7). Il traite trois événements :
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

Exigences du cahier (section 8), appliquées dès la première version. Deux lignes
de ce tableau — la limitation de débit et `AuditLog` — restent des exigences non
réalisées au livrable : voir la section 6.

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
- **Image Docker** : les fuseaux et les cultures sont indispensables (fuseau de l'utilisateur, neuf langues). L'image livrée est basée sur Debian (`mcr.microsoft.com/dotnet/aspnet:10.0`), où `tzdata` et ICU sont présents ; elle installe en plus `fontconfig` et `fonts-dejavu-core`, dont QuestPDF a besoin pour rendre les PDF, y compris les écritures non latines. Sur une image Alpine il faudrait installer `tzdata` et `icu-libs` et désactiver le mode de globalisation invariante (`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`), sinon `TimeZoneInfo.FindSystemTimeZoneById` et les cultures non anglaises échouent. Un test d'intégration vérifie la résolution d'un identifiant IANA dans le conteneur.
- **Proxy inverse** : il termine le HTTPS, transmet `X-Forwarded-For` et `X-Forwarded-Proto`, et l'application les lit avec `ForwardedHeaders`. Sans cela, la limite de débit par adresse IP s'applique au proxy lui-même et les cookies `Secure` posent problème.
- **Une instance de l'application par déploiement** : SignalR n'a pas besoin de « backplane ». Si l'application était un jour répliquée sur plusieurs conteneurs, il faudrait ajouter un backplane (ex. Redis) et un verrou de génération de rapport partagé.

### 6. État réel de la livraison (phase 10)

Les sections 1 à 5 décrivent la conception. Le tableau ci-dessous dit où en est
le code au moment du livrable, pour qu'un lecteur ne prenne pas une intention
pour une fonctionnalité. Il est le point d'entrée de la reprise du projet.

| Élément conçu | État | Détail |
| ------------- | ---- | ------ |
| MVC / Razor, EF Core, SQL Server | **Livré** | Trois zones : `Public`, `Member`, `Admin` |
| Identity, rôles, 2FA, crédits initiaux | **Livré** | 10 crédits à l'inscription (`SleeptrackRules.FreeCreditsOnSignup`) |
| Scoring et tableau de bord | **Livré** | `SleepScoring`, `HabitScoring`, `ScoreService` ; tests unitaires dans `Sleeptrack_Tests` |
| SignalR | **Livré** | `DashboardHub` sur `/hubs/dashboard` |
| Web API + Swagger | **Livré** | `Controllers/Api/JournalController`, Swagger activé en développement avec le flux OAuth |
| Duende IdentityServer + JWT | **Livré** | Clients en mémoire (`Identity/IdentityServerConfiguration`), pas de magasin persistant |
| React | **Partiel** | `ClientReact/` contient deux composants (`react-dashboard.jsx`, `react-night-form.jsx`), pas une application autonome servie séparément. Aucune politique CORS n'est donc configurée : elle devient nécessaire le jour où React est servi depuis une autre origine |
| QuestPDF, MailKit, IA | **Livré** | Repli sans clé : courriel écrit dans le journal en développement, résumé composé localement et annoncé comme tel |
| Stripe Checkout | **Livré** | `StripePaymentService` ; sans clé, écran d'achat simulé |
| Webhook Stripe | **Non livré** | Voir l'encadré ci-dessous |
| Multidevise | **Livré** | Neuf devises, prix propre à chaque marché, choix explicite possible dans les préférences (`Models/Currencies.cs`) |
| Data Protection persisté | **Livré** | `DataProtection:KeysPath`, volume `sleeptrack-keys` dans l'image Docker |
| Stockage des PDF sur volume | **Non livré** | Les PDF sont générés à la demande et renvoyés dans la réponse ; `Storage:ReportsPath` et `Report.PdfPath` ne sont pas utilisés. Un rapport est donc toujours reconstructible depuis les scores enregistrés |
| Limitation de débit (`AddRateLimiter`) | **Non livré** | Décrit en section 4 et en conception métier 8.3, absent de `Program.cs` |
| `AuditLog` | **Non livré** | Conception métier section 10 |
| PostgreSQL | **Non livré** | SQL Server uniquement ; la migration reste une évolution possible |
| CI/CD | **Partiel** | `.gitlab-ci.yml` fait `restore` + `build` + `test`. Pas d'étape de construction d'image ni de déploiement |
| Docker | **Livré** | `Dockerfile` multi-étapes, utilisateur non administrateur, deux volumes |

> **Écart assumé — l'attribution des crédits.** La conception métier (section 7)
> pose que « les crédits ne sont jamais accordés à partir de la page de retour du
> navigateur, seulement via le webhook ». Le code livré n'a pas de webhook : la
> page de retour `Credits/Success` interroge Stripe à nouveau
> (`IPaymentService.IsPaidAsync`) et n'accorde les crédits que si Stripe confirme
> que la session est payée. Le paiement est donc bien vérifié auprès de Stripe et
> non déduit de la redirection, mais la conséquence reste réelle : **si la
> personne ferme l'onglet après avoir payé, elle ne reçoit pas ses crédits tant
> qu'elle ne rouvre pas la page de retour.** Lever cet écart demande d'ajouter
> `POST /webhooks/stripe` (signature vérifiée, anti-CSRF exempté, trois
> événements traités, idempotence par `StripeSessionId`), la page de retour
> devenant alors un simple affichage.

---

## Structure du projet

```
Sleeptrack/
├── Sleeptrack.slnx
├── Sleeptrack_SaaS/
│   ├── Areas/
│   │   ├── Public/        # accueil, compte, articles, équipement, 2FA
│   │   ├── Member/        # nuits, jours, tableau de bord, rapports, crédits, paramètres
│   │   └── Admin/         # utilisateurs, articles, équipement, crédits, rapports
│   ├── Controllers/Api/   # API REST (journal) + filtre anti-CSRF d'en-tête
│   ├── Components/        # view components
│   ├── Data/              # AppDbContext, seed
│   ├── Hubs/              # DashboardHub (SignalR)
│   ├── Identity/          # configuration Duende IdentityServer
│   ├── Migrations/        # migrations EF Core
│   ├── Models/            # entités, ViewModels, SleeptrackRules, Currencies
│   ├── Security/
│   ├── Services/          # scoring, crédits, rapports, PDF, courriel, paiement, IA
│   ├── Views/Shared/      # layouts et partials communs aux trois zones
│   ├── SharedResource.*.resx   # 9 fichiers de traduction, à la racine du projet
│   └── wwwroot/           # css, js, images
├── Sleeptrack_Tests/      # xUnit : scoring, parcours critiques, sécurité
└── ClientReact/           # composants React
```

Les `.resx` ne sont pas dans `Resources/` : ils sont à la racine du projet, à
côté de `SharedResource.cs`, et `IStringLocalizer<SharedResource>` les y trouve.

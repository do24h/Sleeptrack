# Sleeptrack

SaaS de suivi du sommeil : saisie manuelle des nuits et des habitudes, Score de
Sommeil (0-100), tableau de bord en temps réel, rapports premium en PDF envoyés
par courriel, et achat de crédits par carte.

Projet de session — **420-G63-RO Applications Web 3**, Cégep de Rosemont, A-2026.

| Rôle | Personne |
| ---- | -------- |
| Équipe | Cirius Rose Alexandra · Hajji Doha · Reyes Amphy · Ahmed Yumnah |
| Dépôt | `git.dti.crosemont.quebec/2368820/sleeptrack-saas-cirius-hajji-reyes-ahmed` |
| Branche d'intégration | `MainTemp` |

La conception complète est dans [`documentation/`](documentation/) :

- [`analyse_des_besoins.md`](documentation/analyse_des_besoins.md) — besoins, acteurs, règles métier ;
- [`Architecture.md`](documentation/Architecture.md) — architecture technique et état réel de la livraison ;
- [`Conception_Metier.md`](documentation/Conception_Metier.md) — scoring, crédits, rapports, données personnelles ;
- [`Demonstration.md`](documentation/Demonstration.md) — script de la démonstration finale ;
- `maquette/` et `diagramme/` — maquettes Figma et diagrammes.

---

## Pile technique

| Couche | Technologie |
| ------ | ----------- |
| Plateforme | .NET 10 · ASP.NET Core MVC (zones Public / Member / Admin) |
| Vues | Razor, CSS maison, Chart.js |
| Temps réel | SignalR (`/hubs/dashboard`) |
| Données | SQL Server via Entity Framework Core 10 (migrations) |
| Authentification | ASP.NET Core Identity (cookie) + Duende IdentityServer 8 (JWT pour l'API) |
| API | Contrôleurs sous `/api`, documentés par Swagger (Swashbuckle) |
| PDF | QuestPDF 2026.9 |
| Courriel | MailKit 5 |
| Paiement | Stripe.net 53 (Checkout) |
| Tests | xUnit (`Sleeptrack_Tests`) |

---

## Lancer le projet sur Windows

1. Ouvrir `Sleeptrack/Sleeptrack.slnx` dans **Visual Studio 2026**.
2. Appliquer les migrations. Dans la console du gestionnaire de paquets :

   ```powershell
   dotnet ef database update --project Sleeptrack\Sleeptrack_SaaS\Sleeptrack_SaaS.csproj
   ```

   La chaîne de connexion de développement pointe sur LocalDB
   (`appsettings.Development.json`), donc rien à installer de plus.
3. Démarrer le profil **https** (`Ctrl+F5`) : l'application écoute sur
   <https://localhost:7036>.

> Les vues Razor sont **compilées à la génération** dans ce projet : après une
> modification d'un `.cshtml`, faire `Ctrl+Shift+B` avant de recharger la page.

### Compte administrateur

Le premier démarrage crée un administrateur si `Admin__Email` et
`Admin__Password` sont définis dans l'environnement. Un compte déjà créé garde
son mot de passe.

### Secrets

**Aucune clé ne va dans `appsettings.json` ni dans le dépôt.** En développement,
on passe par les secrets utilisateur :

```powershell
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project Sleeptrack\Sleeptrack_SaaS\Sleeptrack_SaaS.csproj
```

Clés reconnues : `Stripe:SecretKey`, `Email:Smtp*`, `Ai:ApiKey`, `Ai:Endpoint`,
`Ai:Model`, `Admin:Email`, `Admin:Password`. Chacune est facultative : sans clé
Stripe, l'achat retombe sur un écran simulé ; sans SMTP en développement, le
courriel est écrit dans le journal ; sans clé d'IA, le résumé du rapport est
composé localement à partir des scores et annoncé comme tel.

### Tests

```powershell
dotnet test Sleeptrack\Sleeptrack.slnx
```

Le pipeline GitLab (`.gitlab-ci.yml`) exécute `restore`, `build` et `test` à
chaque poussée et à chaque demande de fusion.

---

## Lancer le projet avec Docker

Depuis la racine du dépôt, copier `.env.example` vers `.env` et renseigner
`ConnectionStrings__DefaultConnection` avec une base SQL Server accessible depuis
le conteneur, sur laquelle les migrations ont déjà été appliquées. Pour un SQL
Server installé sur le poste avec Docker Desktop, utiliser son port TCP avec
`host.docker.internal` comme hôte. LocalDB ne fonctionne qu'au lancement Windows.

```sh
docker build -t sleeptrack .
docker run --rm --name sleeptrack --env-file .env -p 127.0.0.1:8080:8080 \
  -v sleeptrack-keys:/app/data/keys -v sleeptrack-photos:/app/data/photos sleeptrack
```

L'application répond sur <http://localhost:8080>. Pour un déploiement derrière un
proxy HTTPS, renseigner `ReverseProxy__KnownProxy` avec l'adresse IP du proxy vue
par le conteneur ; le proxy doit transmettre `X-Forwarded-Proto` et
`X-Forwarded-For`. Les deux volumes conservent les clés de session et les photos
entre les redémarrages. Les PDF de rapports sont générés à la demande et ne sont
pas stockés.

---

## Organisation du code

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
│   ├── Models/            # entités, ViewModels, règles (SleeptrackRules, Currencies)
│   ├── Security/
│   ├── Services/          # scoring, crédits, rapports, PDF, courriel, paiement, IA
│   ├── Views/Shared/      # layouts et partials communs aux trois zones
│   ├── SharedResource.*.resx   # 9 fichiers de traduction
│   └── wwwroot/           # css, js, images
├── Sleeptrack_Tests/      # xUnit
└── ClientReact/           # composants React du tableau de bord et du formulaire de nuit
```

Les fichiers `.resx` sont à la racine du projet, pas dans `Resources/`, et sont
lus par `IStringLocalizer<SharedResource>`.

---

## Travailler sur le projet

- Une branche par story : `feature/<sujet>`, fusionnée dans `MainTemp` par
  demande de fusion relue par une coéquipière.
- Tout texte affiché passe par les `.resx` — aucun libellé écrit en dur dans une
  vue.
- Toute action qui modifie des données est protégée par le jeton anti-CSRF et
  filtre sur l'utilisateur connecté.

# Conception métier — Sleeptrack

Description des traitements complexes propres au projet : scoring, recalcul en temps réel, crédits et paiements, génération de rapports, assistance IA, données personnelles et multilinguisme.

---

## 1. Conventions générales

| Sujet                         | Règle                                                                                                                                                                                                                                                                                               |
| ----------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Une entrée par nuit           | Index unique `(UserId, Date)` sur `SleepEntry`, `HabitEntry` et `SleepScore`                                                                                                                                                                                                                        |
| Sens de `Date` (`SleepEntry`) | `Date` = jour où la nuit commence. La nuit du 10 octobre va du 10 au 11 octobre, même si le coucher a lieu après minuit                                                                                                                                                                             |
| Sens de `Date` (`HabitEntry`) | `Date` = la journée qui précède la nuit du même `Date`. Les habitudes de la journée du 10 octobre (caféine, alcool, écran du soir, exercice, stress, siestes) se rattachent donc à la nuit du 10 au 11. La `HabitEntry` et la `SleepEntry` de même `Date` forment le couple utilisé pour la caféine |
| Fuseau horaire                | Les heures saisies sont des heures locales de l'utilisateur (`User.Timezone`, identifiant IANA, voir section 1.2). Les calculs se font en heure locale, les `CreatedAt` sont stockés en UTC. Le moteur de scoring reçoit le fuseau en entrée (section 2.2)                                          |
| Changement d'heure (DST)      | Le temps au lit se calcule sur les instants réels (coucher et lever convertis avec le fuseau), pas sur la simple différence d'horloge. Une nuit de changement d'heure dure donc 1 h de plus ou de moins                                                                                             |
| Coucher                       | Si `Bedtime` ≥ 12:00, le coucher est à `Date`. Si `Bedtime` < 12:00, il est à `Date + 1` (après minuit) \*\*                                                                                                                                                                                        |
| Lever                         | Le lever est la **première occurrence de `WakeTime` après le coucher**. Exemples : coucher 23:00, lever 07:00 → lever à `Date + 1` ; coucher 01:00 (à `Date + 1`), lever 09:00 → même jour `Date + 1` ; coucher 13:00, lever 21:00 (travail de nuit) → lever à `Date`, le même jour                 |
| Données sensibles             | Les données de sommeil sont sensibles : export et suppression de compte, consentement clair (voir section 11)                                                                                                                                                                                       |
| Non médical                   | L'application informe et suit, elle ne diagnostique jamais . Un avertissement apparaît dans les rapports et les résumés IA                                                                                                                                                                          |
| Langue                        | Interface, validation, PDF, courriels et résumé IA suivent la langue de l'utilisateur : FR, EN ou ES (voir section 12)                                                                                                                                                                              |

### 1.1 Validation des champs

Le cahier demande une validation **serveur** des notes, réveils et plages de valeurs . Les bornes exactes ci-dessous sont une proposition de l'équipe. Elles sont appliquées dans la couche Services (donc identiques pour MVC et pour l'API), avec des attributs de validation pour les règles d'un seul champ et une validation du modèle complet pour les règles qui combinent plusieurs champs. Les messages d'erreur sont localisés (`.resx`, section 12) et liés aux champs (`aria-describedby`). La validation côté navigateur n'est qu'un confort.

**`SleepEntry`**

| Champ                 | Règle                                                                                                                                                              |
| --------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Date`                | Obligatoire. Pas dans le futur (par rapport à la date du jour dans `User.Timezone`). Pas plus de 5 ans dans le passé. Unique par utilisateur (une entrée par nuit) |
| `Bedtime`, `WakeTime` | Obligatoires, heures au format `HH:mm` (précision d'une minute)                                                                                                    |
| Temps au lit          | Entre 1 h et 16 h après le calcul de la section 1 (coucher et lever). Sinon rejet                                                                                  |
| `SleepOnsetMinutes`   | Entier de 0 à 300. Valeur par défaut : 0                                                                                                                           |
| `Awakenings`          | Entier de 0 à 20. Valeur par défaut : 0                                                                                                                            |
| `QualityRating`       | Entier de 1 à 10, obligatoire                                                                                                                                      |
| `RefreshmentRating`   | Entier de 1 à 10, obligatoire                                                                                                                                      |
| `Notes`               | Optionnel, 1000 caractères au maximum. Le texte est toujours encodé à l'affichage (Razor le fait par défaut), jamais interprété comme du HTML                      |

Une combinaison où `SleepOnsetMinutes + Awakenings × 5` dépasse le temps au lit n'est pas rejetée : la durée réelle vaut 0 (section 2.9).

**`HabitEntry`**

| Champ                    | Règle                                                                                                                        |
| ------------------------ | ---------------------------------------------------------------------------------------------------------------------------- |
| `Date`                   | Mêmes règles que pour `SleepEntry` (obligatoire, pas dans le futur, pas plus de 5 ans dans le passé, unique par utilisateur) |
| `CaffeineLastTime`       | Optionnel (vide = aucune caféine ce jour-là). Heure `HH:mm` de la journée `Date`                                             |
| `AlcoholDrinks`          | Entier de 0 à 20                                                                                                             |
| `ScreenMinutesBeforeBed` | Entier de 0 à 600                                                                                                            |
| `ExerciseMinutes`        | Entier de 0 à 480                                                                                                            |
| `StressLevel`            | Entier de 1 à 10, obligatoire                                                                                                |
| `NapMinutes`             | Entier de 0 à 480                                                                                                            |
| `Notes`                  | Optionnel, 1000 caractères au maximum, encodé à l'affichage                                                                  |

**Inscription et profil `User`**

| Champ              | Règle                                                                                                                                                                                 |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Courriel           | Format valide, unique, confirmé par un lien avant la première connexion                                                                                                               |
| Mot de passe       | Politique d'Identity : 10 caractères minimum, avec majuscule, minuscule et chiffre                                                                                                    |
| `DateOfBirth`      | Obligatoire. Pas dans le futur. Âge minimal de 14 ans (au Québec, le consentement d'un mineur de moins de 14 ans relève du titulaire de l'autorité parentale), âge maximal de 120 ans |
| `TargetSleepHours` | Voir section 1.2                                                                                                                                                                      |
| `Timezone`         | Voir section 1.2                                                                                                                                                                      |
| `Goal`             | But personnel, texte libre optionnel de 200 caractères au maximum                                                                                                                     |
| Consentement       | Case obligatoire (section 11.1)                                                                                                                                                       |

### 1.2 `TargetSleepHours` et `Timezone`

Ces deux champs du profil entrent dans le calcul du score : ils méritent des règles précises.

**`TargetSleepHours`**

- Nombre décimal de 4,0 à 12,0 par pas de 0,5 (ex. 7,5). Valeur proposée par défaut à l'inscription : 8,0 (section 2.9).
- Converti en minutes pour le moteur (`targetMinutes`, section 2.8).

**`Timezone`**

- Identifiant IANA (ex. `America/Toronto`, `Africa/Casablanca`), vérifié côté serveur avec `TimeZoneInfo.FindSystemTimeZoneById`. Un identifiant inconnu est rejeté.
- À l'inscription, le formulaire propose le fuseau détecté par le navigateur. Si la détection échoue, la valeur par défaut vient de SiteConfig (jamais codée en dur), par exemple `America/Toronto`.
- L'application doit fonctionner dans le conteneur Docker : les données de fuseaux (`tzdata`) doivent y être présentes (architecture, section 5).

**Quand l'un de ces deux champs change**

Le score d'une ancienne nuit dépend de l'objectif (score de durée) et du fuseau (temps au lit lors d'un changement d'heure). Pour garder le scoring **déterministe** et cohérent, un changement de `TargetSleepHours` ou de `Timezone` déclenche le **recalcul de tous les `SleepScore` de l'utilisateur**, dans une seule transaction, puis un seul message SignalR (section 4.1). Le volume reste faible (une nuit par jour). Le `HabitScore` est recalculé en même temps (la caféine dépend de l'heure de coucher, donc du fuseau).

---

## 2. Moteur de scoring

Classe `ScoringEngine` (C#), sans dépendance à la base de données, à l'horloge système ni à l'IA.

### 2.1 Principes

- **Déterministe** : mêmes entrées, même score.
- **Idempotent** : recalculer ne crée pas de doublon, l'enregistrement `SleepScore` est mis à jour (upsert sur `(UserId, Date)`).
- **Pur** : le moteur reçoit des données et retourne un résultat. Il n'utilise jamais `DateTime.Now`. La fenêtre de 14 jours est calculée à partir de `Date`, pas de la date du jour.
- **Aucun appel IA** dans le calcul.

```
Score de Sommeil = DurationScore (0-40) + QualityScore (0-30) + RoutineScore (0-30)
```

### 2.2 Entrées et sorties

| Entrée                        | Source                                                                                                                                                                                           |
| ----------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `SleepEntry` de la nuit       | `Bedtime`, `WakeTime`, `SleepOnsetMinutes`, `Awakenings`, `QualityRating`, `RefreshmentRating`                                                                                                   |
| Entrées des 14 derniers jours | Pour la régularité                                                                                                                                                                               |
| Objectif de sommeil           | `User.TargetSleepHours`                                                                                                                                                                          |
| Fuseau horaire                | `User.Timezone` (passé au moteur comme paramètre, pour calculer les instants réels du coucher et du lever, notamment lors d'un changement d'heure). Le moteur ne lit jamais le fuseau du serveur |

Sortie : un `SleepScore` avec `DurationScore`, `QualityScore`, `RoutineScore`, `TotalScore` et `ComponentsJson` (détail des sous-scores).

### 2.3 Durée réelle de sommeil

```
tempsAuLit    = lever − coucher        (instants réels, voir section 1)
dureeReelle   = tempsAuLit − SleepOnsetMinutes − (Awakenings × 5 min)
```

La durée réelle ne peut pas être négative : on la borne à 0.

### 2.4 Score de durée (0-40)

Comparaison de la durée réelle avec l'objectif de l'utilisateur :

| Écart absolu avec l'objectif | Points |
| ---------------------------- | ------ |
| ≤ 30 min                     | 40     |
| ≤ 1 h                        | 32     |
| ≤ 1 h 30                     | 24     |
| ≤ 2 h                        | 16     |
| ≤ 3 h                        | 8      |
| > 3 h                        | 0      |

L'écart est **absolu** : dormir beaucoup plus que l'objectif est pénalisé comme dormir moins. C'est un choix de l'équipe, à confirmer avec le client (point 1 de la section 14).

### 2.5 Score de qualité (0-30)

| Sous-composante       | Max | Formule                                                                                                              |
| --------------------- | --- | -------------------------------------------------------------------------------------------------------------------- |
| Qualité subjective    | 15  | `QualityRating / 10 × 15`                                                                                            |
| Efficacité du sommeil | 10  | `efficacité = dureeReelle / tempsAuLit`. ≥ 90 % → 10 points, ≤ 65 % → 0 point, interpolation linéaire entre les deux |
| Sensation de repos    | 5   | `RefreshmentRating / 10 × 5`                                                                                         |

### 2.6 Score de régularité (0-30)

Calculé sur les **14 derniers jours** se terminant à `Date` (inclus) :

| Sous-composante                  | Max | Règle                                                                                       |
| -------------------------------- | --- | ------------------------------------------------------------------------------------------- |
| Écart-type de l'heure de coucher | 15  | σ ≤ 15 min → 15 points, σ ≥ 90 min → 0 point, interpolation linéaire : `15 × (90 − σ) / 75` |
| Écart-type de l'heure de lever   | 15  | Même formule                                                                                |

Deux difficultés particulières :

1. **Passage de minuit.** Un coucher à 23:50 et un autre à 00:10 sont proches, mais leurs heures brutes sont éloignées. Les heures sont donc converties en **minutes écoulées depuis 12:00** (`(minutesDuJour − 720) mod 1440`) avant de calculer l'écart-type. La même conversion s'applique au lever. Limite connue : une personne dont le lever oscille autour de midi verrait son écart-type faussé, cas rare à confirmer avec le client.
2. **Peu de données.** Avec moins de 3 entrées dans la fenêtre, l'écart-type n'est pas significatif. Le `RoutineScore` est alors fixé à une valeur neutre de 15/30 et `ComponentsJson` contient `"insufficientData": true`. L'interface affiche « pas assez de données ».

On utilise l'écart-type de population, toujours le même, pour garder le calcul reproductible.

### 2.7 Arrondi et bornes

- L'arrondi se fait **une seule fois, sur chaque composante** (Durée, Qualité, Régularité), à partir de la somme des sous-scores non arrondis (`MidpointRounding.AwayFromZero`), puis la composante est bornée à son maximum (40, 30, 30). Les sous-scores du JSON sont affichés avec une décimale, à titre informatif.
- `TotalScore` = somme des trois composantes, borné entre 0 et 100.

### 2.8 Contenu de `ComponentsJson`

```json
{
  "duration": {
    "actualMinutes": 432,
    "targetMinutes": 480,
    "gapMinutes": 48,
    "score": 32
  },
  "quality": {
    "subjective": 10.5,
    "efficiency": 8.8,
    "refreshment": 3.0,
    "efficiencyRatio": 0.87,
    "score": 22
  },
  "routine": {
    "bedtimeStdDevMin": 28,
    "wakeStdDevMin": 19,
    "bedtimeScore": 12.4,
    "wakeScore": 14.2,
    "insufficientData": false,
    "score": 27
  },
  "algorithmVersion": 1
}
```

`algorithmVersion` permet de faire évoluer le barème sans casser l'historique.

### 2.9 Cas limites à gérer

| Cas                                                              | Comportement                                                                                                                                                              |
| ---------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Lever avant le coucher                                           | Impossible par construction (le lever est la première occurrence de `WakeTime` après le coucher). Un lever égal au coucher donne 24 h et est rejeté par la règle suivante |
| Temps au lit < 1 h ou > 16 h                                     | Rejet à la validation serveur \*\*                                                                                                                                        |
| `SleepOnsetMinutes + Awakenings × 5` ≥ temps au lit              | Durée réelle = 0, score de durée = 0                                                                                                                                      |
| Notes hors 1-10                                                  | Rejet à la validation serveur                                                                                                                                             |
| Aucun objectif sur le profil                                     | Valeur par défaut de 8 h                                                                                                                                                  |
| Nuit de changement d'heure (DST)                                 | Temps au lit calculé sur les instants réels avec le fuseau de l'utilisateur (voir section 1)                                                                              |
| Sommeil de jour (coucher ≥ 12:00 et lever le même jour)          | Géré par la règle du lever (section 1)                                                                                                                                    |
| Déplacement de la `Date` d'une entrée vers une date déjà occupée | Rejet : une seule entrée par nuit                                                                                                                                         |

---

## 3. Score d'habitudes (0-100)

Score **informatif** : il n'entre pas dans le Score de Sommeil. Il part de 100 et reçoit des pénalités plafonnées .

| Habitude               | Règle                                                                                                                                     | Pénalité max |
| ---------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- | ------------ |
| Caféine                | Heures entre `CaffeineLastTime` et le coucher : ≥ 8 h → 0, 6 à 8 h → −5, 4 à 6 h → −10, < 4 h → −20. Sans caféine saisie, aucune pénalité | −20          |
| Alcool                 | 0 verre → 0, 1 → −5, 2 → −10, ≥ 3 → −20                                                                                                   | −20          |
| Écran avant le coucher | ≤ 30 min → 0, ≤ 60 → −5, ≤ 120 → −10, > 120 → −15                                                                                         | −15          |
| Exercice               | ≥ 20 min → 0, < 20 min → −10                                                                                                              | −10          |
| Stress (1-10)          | 1-3 → 0, 4-6 → −5, 7-8 → −10, 9-10 → −15                                                                                                  | −15          |
| Siestes                | ≤ 30 min → 0, 31-60 → −5, > 60 → −10                                                                                                      | −10          |

```
HabitScore = 100 − somme des pénalités
```

La somme maximale des pénalités est de 90 (20 + 20 + 15 + 10 + 15 + 10) : le `HabitScore` reste donc toujours entre 10 et 100, sans besoin de borne inférieure.

### 3.1 Cas particuliers

- **Aucune `HabitEntry` pour la date** : `HabitScore = null`. L'interface affiche « pas de données » (jamais 100, qui serait trompeur). Cette règle est unique, elle s'applique aussi après suppression d'une `HabitEntry`. C'est pourquoi `HabitScore` est nullable dans `SleepScore` (extension au modèle client, point 9 de la section 14).
- **Caféine : calcul de l'intervalle.** `CaffeineLastTime` est une heure de la journée `Date` (section 1). L'intervalle est `coucher − (Date + CaffeineLastTime)`, calculé sur les instants réels (fuseau et changement d'heure inclus). Si la caféine est prise **après** l'heure de coucher (intervalle négatif, par exemple un coucher à 22:00 le jour `Date` et une caféine à 22:30), l'intervalle est traité comme « < 4 h » : pénalité de −20. Si le coucher est après minuit (à `Date + 1`), l'intervalle compte les heures jusqu'à cet instant.
- **Caféine sans `SleepEntry`** : le calcul de la caféine a besoin de l'heure de coucher de la `SleepEntry` de la même `Date`. Si elle n'existe pas encore, la pénalité caféine est ignorée et recalculée dès que la `SleepEntry` est saisie.
- **Stockage** : le `HabitScore` est stocké dans `SleepScore` (modèle client). Tant qu'il n'existe pas de `SleepEntry` pour la date, il n'y a pas de ligne `SleepScore` : le `HabitScore` est alors calculé à la volée pour l'affichage, puis enregistré avec le `SleepScore` dès que la `SleepEntry` est saisie.

---

## 4. Recalcul en cascade et temps réel (SignalR)

### 4.1 Ce qui est recalculé selon l'entrée modifiée

| Changement (date `D`)                                                           | Recalcul                                                                                                                                                                                                                                                                                                                                                                            |
| ------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Création ou modification d'une `SleepEntry` (même `Date`)                       | Le `SleepScore` de `D` est créé ou mis à jour (upsert), puis ceux de `D + 1` à `D + 13` qui existent déjà sont recalculés (la régularité utilise les 14 derniers jours). Le `HabitScore` de `D` est aussi recalculé, à cause de la caféine (heure de coucher)                                                                                                                       |
| **Changement de la `Date` d'une `SleepEntry`** (de `D_ancienne` à `D_nouvelle`) | Traité comme une suppression à `D_ancienne` suivie d'une création à `D_nouvelle`, dans la même transaction : le `SleepScore` de `D_ancienne` est supprimé, ceux de `D_ancienne + 1` à `D_ancienne + 13` sont recalculés, puis ceux de `D_nouvelle` à `D_nouvelle + 13` sont calculés. Le `HabitScore` des deux dates est recalculé. Rejeté si une entrée existe déjà à `D_nouvelle` |
| Suppression d'une `SleepEntry`                                                  | Le `SleepScore` de `D` est supprimé, puis les scores de `D + 1` à `D + 13` sont recalculés (la nuit supprimée sort de leur fenêtre de 14 jours). Le `HabitScore` de `D` est dès lors calculé à la volée, sans pénalité caféine (section 3.1)                                                                                                                                        |
| Création ou modification d'une `HabitEntry`                                     | Seulement le `HabitScore` de `D`. Les habitudes n'entrent pas dans le Score de Sommeil ni dans la régularité, donc pas de cascade                                                                                                                                                                                                                                                   |
| Changement de la `Date` d'une `HabitEntry`                                      | Le `HabitScore` de `D_ancienne` devient `null`, celui de `D_nouvelle` est calculé. Rejeté si une `HabitEntry` existe déjà à `D_nouvelle`                                                                                                                                                                                                                                            |
| Suppression d'une `HabitEntry`                                                  | `HabitScore = null` pour `D` (section 3.1)                                                                                                                                                                                                                                                                                                                                          |
| Changement de `TargetSleepHours` ou de `Timezone` (profil)                      | Recalcul de tous les `SleepScore` et `HabitScore` de l'utilisateur, dans une seule transaction (section 1.2)                                                                                                                                                                                                                                                                        |

### 4.2 Déroulement

Déclencheurs : création, modification (y compris de la `Date`) ou suppression d'une `SleepEntry` ou d'une `HabitEntry`, ou changement de l'objectif ou du fuseau dans le profil.

1. Le contrôleur valide l'entrée côté serveur (plages, une entrée par nuit, section 1.1).
2. Dans **une seule transaction** : sauvegarde de l'entrée, puis recalcul selon le tableau 4.1 (upsert).
3. Après le _commit_ seulement, le service envoie les nouveaux scores via `IHubContext<DashboardHub>`.
4. Le hub publie dans le groupe privé `user-{userId}` un message `ScoresUpdated` contenant la liste des dates touchées (jusqu'à 14 jours par fenêtre recalculée, plus les dates supprimées, ou tout l'historique après un changement de profil), avec pour chacune les trois composantes, le total, le `HabitScore` (éventuellement `null`) et les points de tendance mis à jour.
5. Le tableau de bord ouvert met à jour la carte du score et les graphiques Chart.js **sans rechargement**. La mise à jour est annoncée aux technologies d'assistance (région `aria-live`).

### 4.3 Règles

- Un utilisateur rejoint uniquement son propre groupe (`[Authorize]` sur le hub, l'identifiant vient du jeton ou du cookie, jamais d'un paramètre client).
- Pas de message avant le _commit_ : si la transaction échoue, rien n'est envoyé.
- Si la connexion SignalR tombe, le tableau de bord se recharge à la reconnexion (`onreconnected`).
- Le message ne contient aucune donnée personnelle superflue (ni courriel, ni notes).
- Avec React (phases 7 et 8), la connexion au hub exige une origine autorisée par la politique CORS (architecture, section 3) et un jeton transmis par `accessTokenFactory`. La chaîne de requête du hub n'est jamais journalisée.

---

## 5. Tendances 7 / 30 / 90 jours

| Élément           | Règle                                                                           |
| ----------------- | ------------------------------------------------------------------------------- |
| Fenêtre           | Les N derniers jours se terminant à la dernière date avec un score              |
| Séries            | Score total, durée réelle, régularité (σ coucher et σ lever)                    |
| Jours sans entrée | Ne sont pas comptés comme 0, ils apparaissent comme des trous dans le graphique |
| Moyenne affichée  | Moyenne des jours disponibles. Indication « n jours sur N »                     |
| Comparaison       | Écart avec la période précédente de même longueur (si assez de données)         |

---

## 6. Système de crédits

### 6.1 Règles

| Règle             | Détail                                                                                                                                            |
| ----------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| Octroi initial    | 10 crédits à l'inscription (`FreeGrant`), une seule fois. Voir la proposition de la section 11.4 pour empêcher le contournement par réinscription |
| Coût d'un rapport | Exactement 1 crédit (`Spend`)                                                                                                                     |
| Blocage           | Génération refusée si le solde est inférieur à 1                                                                                                  |
| Achat             | 30 crédits pour 10 $ US (`Purchase`)                                                                                                              |
| Historique        | Toute opération crée une ligne `CreditTransaction` avec `Amount`, `Balance` (solde après opération) et `ReferenceId`                              |

Le solde courant est le `Balance` de la dernière transaction de l'utilisateur, où « dernière » signifie **`Id` le plus élevé** (et non `CreatedAt`, car deux transactions peuvent partager le même horodatage).

### 6.2 Cohérence et concurrence

- Pour **toute écriture de crédits** (`FreeGrant`, `Purchase`, `Spend`), la lecture du solde, les vérifications, le calcul du nouveau `Balance` et l'écriture de la `CreditTransaction` s'effectuent dans **une même transaction de base de données**.
- **Contrôle de concurrence commun :** au début de chaque opération, on charge l'utilisateur et son `ConcurrencyStamp`, puis on modifie ce jeton et on enregistre sa modification dans la même transaction que l'écriture de crédits. Cette protection s'applique à l'octroi initial, à l'achat et à la dépense : un achat et une dépense simultanés ne peuvent donc pas valider deux soldes calculés à partir du même ancien solde.
- **En cas de conflit de concurrence**, toute la transaction est annulée. L'opération est retentée dans une nouvelle transaction, avec un nombre limité de tentatives : l'utilisateur et son jeton sont rechargés, le solde est relu et les vérifications sont refaites. Une dépense est refusée si le solde est devenu insuffisant. Les contraintes d'idempotence empêchent les opérations en double. Cette approche fonctionne aussi sur PostgreSQL.
- **Idempotence garantie par la base de données.** Une vérification applicative seule ne suffit pas si deux requêtes passent en même temps. On ajoute des index uniques filtrés sur `CreditTransaction` :

| Index unique    | Filtre                                                                             | Garantie                                                                                          |
| --------------- | ---------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| `(UserId)`      | `Type = FreeGrant`, sauf le compte système « utilisateur supprimé » (section 11.3) | Un seul octroi initial par utilisateur, même avec deux inscriptions simultanées                   |
| `(ReferenceId)` | `Type = Purchase`                                                                  | Une seule transaction d'achat par `Order`, même si Stripe livre le webhook deux fois en parallèle |
| `(ReferenceId)` | `Type = Spend`                                                                     | Un seul débit par `Report`                                                                        |

Si l'insertion viole un de ces index, la transaction est annulée et l'opération est traitée comme déjà effectuée (aucune erreur visible pour l'utilisateur, aucun crédit en double). Ces index ne changent aucune donnée du client (extension technique, point 9 de la section 14).

**Portabilité.** Le filtre de l'index `FreeGrant` exclut le compte système par son identifiant : cet identifiant est donc une **constante fixe** définie dans le seed de migration (pas un GUID généré à l'exécution). La syntaxe du filtre diffère entre SQL Server (`[Type] = …`) et PostgreSQL (`"Type" = …`) : après le changement de moteur, les migrations sont régénérées et un test d'intégration vérifie que les trois index rejettent bien un doublon.

### 6.3 Dépense d'un crédit pour un rapport

La génération (agrégation, IA, PDF) est lente. On ne garde donc **aucune** transaction de base de données ouverte pendant ce temps : le débit se fait dans une transaction courte, à la fin.

```
1. Vérifier le solde ≥ 1, sinon refuser (message clair + lien vers l'achat)
2. Générer le rapport : agrégation, recommandations, résumé IA, PDF (voir section 8)
3. Si la génération échoue : arrêt, aucun crédit n'est débité, aucun Report n'est créé
4. Sinon, ouvrir une transaction courte avec contrôle de concurrence :
   a. relire le solde, vérifier qu'il est toujours ≥ 1
   b. créer le Report et la CreditTransaction (Spend, Amount = −1, ReferenceId = Report.Id)
   c. valider
5. Si le débit échoue après les tentatives prévues en section 6.2
   (solde devenu insuffisant ou conflit de concurrence persistant) :
   le PDF généré est supprimé et le rapport est refusé.
```

Conséquence : avec un seul crédit et deux demandes simultanées, les deux peuvent générer un PDF, mais une seule est validée à l'étape 4. La limite « une génération à la fois par utilisateur » (section 8.3) réduit aussi ce cas en pratique.

---

## 7. Achat de crédits (Stripe)

1. L'utilisateur choisit l'achat : création d'une `Order` au statut `Pending` et d'une session Stripe Checkout (30 crédits, paiement par carte seulement). `StripeSessionId` est enregistré, avec un **index unique** sur cette colonne. Le montant dépend de la devise affichée : chaque marché a son prix, fixé dans `Models/Currencies.cs` et jamais converti depuis une devise de référence (14 CAD, 10 USD, 9 EUR, 1500 JPY…). La devise suit la langue de l'interface, sauf si l'utilisateur en a choisi une explicitement dans ses préférences.
2. L'utilisateur paie sur la page Stripe.
3. Stripe appelle le **webhook** `checkout.session.completed`. La signature du webhook est vérifiée.
4. Le service retrouve l'`Order` par `StripeSessionId`. Si elle est déjà `Paid`, il ne fait rien (**idempotence**, car Stripe peut renvoyer l'événement).
5. Si le champ `payment_status` de la session vaut `paid`, dans une transaction : `Order.Status = Paid`, `CreditsGranted = 30`, création d'une `CreditTransaction` de type `Purchase` (`ReferenceId` = `Order.Id`). Si `payment_status` ne vaut pas `paid`, aucun crédit n'est accordé et l'`Order` reste `Pending`. Si deux livraisons simultanées du même événement arrivent, l'index unique `(ReferenceId)` filtré sur `Purchase` (section 6.2) en laisse passer une seule : l'autre est annulée et ignorée.
6. Autres événements traités par le webhook :
   - `checkout.session.expired` : `Order.Status = Cancelled`, aucun crédit ;
   - `checkout.session.async_payment_failed` : `Order.Status = Failed`, aucun crédit.

   Un événement qui concerne une `Order` déjà `Paid` ne la fait jamais revenir en arrière. Un événement d'un type non traité reçoit une réponse 200 sans action.

Valeurs possibles de `Order.Status` : `Pending`, `Paid`, `Cancelled`, `Failed`.

Règles : les crédits ne sont jamais accordés à partir de la page de retour du navigateur, seulement via le webhook. Les clés Stripe sont dans les variables d'environnement. La création d'une session d'achat est limitée en débit (section 8.3).

> **État au livrable (phase 10).** Les points 3 à 6 décrivent un webhook qui
> n'existe pas encore dans le code. Ce qui est livré : la page de retour
> `Credits/Success` ne croit pas la redirection sur parole, elle redemande à
> Stripe l'état de la session (`IPaymentService.IsPaidAsync`) et n'accorde les
> crédits que si Stripe répond `paid`. La vérification auprès de Stripe est donc
> bien faite, mais elle dépend du retour du navigateur : **une personne qui ferme
> l'onglet après avoir payé ne reçoit ses crédits qu'en rouvrant la page de
> retour.** L'idempotence est assurée par le statut de l'`Order` et par l'index
> unique sur `StripeSessionId`. Pour lever l'écart, il faut ajouter
> `POST /webhooks/stripe` : `[AllowAnonymous]`, `[IgnoreAntiforgeryToken]`,
> signature vérifiée avec `EventUtility.ConstructEvent`, les trois événements
> ci-dessus, réponse 200 pour tout autre type. La page de retour devient alors un
> simple affichage.

---

## 8. Génération d'un rapport premium

Entrée : plage de dates `[DateRangeStart, DateRangeEnd]` choisie par l'utilisateur.
Le parcours ci-dessous décrit le fonctionnement complet à l’issue de la phase 9.

1. **Validation** : plage valide (début ≤ fin, pas dans le futur, 366 jours au maximum), au moins une nuit scorée dans la plage, solde ≥ 1, limites de débit respectées (section 8.3).
2. **Agrégation** : lecture des `SleepScore`, `SleepEntry` et `HabitEntry` de la plage. Moyennes, meilleure et pire nuit, tendances, régularité.
3. **Décomposition des scores** : durée, qualité, régularité, habitudes (`ScoresJson`).
4. **Recommandations par règles** : le moteur de règles (déterministe) produit des recommandations à partir de seuils (`RecommendationsJson`), selon le catalogue de la section 8.1.
5. **Résumé narratif IA** (section 9) : reformulation de ce qui précède. Le texte est conservé dans `ScoresJson` (clé `aiSummary`) pour pouvoir régénérer le PDF ou renvoyer le courriel, sans ajouter de champ au modèle client.
6. **PDF** : QuestPDF produit le document, dans la langue de l'utilisateur. Il est enregistré sur le volume des rapports (section 8.2) sous un nom de fichier en GUID, car `Report.Id` n'existe pas encore à cette étape. Le chemin relatif est conservé dans `PdfPath`.
7. **Débit et enregistrement** : transaction courte selon la section 6.3 (création du `Report` et débit de 1 crédit). Si cette étape échoue, le PDF est supprimé.
8. **Livraison** : téléchargement depuis l'application et envoi par courriel (MailKit). Cette étape vient après le débit : un échec d'envoi n'annule rien.

**Mise en œuvre selon le planning du cahier des charges.** En **phase 4**, les rapports et leur contenu sont réalisés : validation, agrégation des données, décomposition des scores, recommandations par règles, enregistrement et affichage du rapport en page HTML, avec débit de 1 crédit.

En **phase 9**, les fonctionnalités complémentaires sont intégrées : génération des PDF avec QuestPDF, envoi par courriel avec MailKit, achat de crédits avec Stripe et résumé narratif par IA.

**Règles :** le PDF ne contient que les données de l'utilisateur connecté ; le téléchargement vérifie que le rapport lui appartient ; le courriel part vers l'adresse du compte seulement. En cas d'échec d'envoi, le rapport reste téléchargeable, aucun crédit supplémentaire n'est débité et l'utilisateur peut redemander l'envoi sans frais (dans la limite de la section 8.3).

### 8.1 Catalogue de recommandations par règles

Le moteur évalue les règles ci-dessous sur la plage du rapport. Les règles sur les habitudes ne s'appliquent que s'il existe au moins 3 jours de données d'habitudes dans la plage. Si la plage contient moins de 3 nuits scorées, une seule recommandation est produite (`DATA_FEW`) et les autres règles sont ignorées.

| Code              | Déclencheur (sur la plage)                                                                                                           | Priorité |
| ----------------- | ------------------------------------------------------------------------------------------------------------------------------------ | -------- |
| `DUR_SHORT`       | Durée réelle moyenne ≤ objectif − 60 min                                                                                             | 1        |
| `REG_BED`         | Moyenne des σ de coucher des nuits scorées > 60 min (régularité du coucher faible)                                                   | 2        |
| `REG_WAKE`        | Moyenne des σ de lever > 60 min : fixer une heure de lever                                                                           | 3        |
| `CAFF_LATE`       | Caféine prise moins de 6 h avant le coucher pendant au moins 30 % des nuits qui ont les deux données : réduire la caféine après 14 h | 4        |
| `SCREEN_LATE`     | Plus de 60 min d'écran avant le coucher pendant au moins 30 % des jours                                                              | 5        |
| `EFF_LOW`         | Efficacité moyenne du sommeil < 80 %                                                                                                 | 6        |
| `ALCOHOL`         | 2 verres ou plus pendant au moins 30 % des jours                                                                                     | 7        |
| `STRESS_HIGH`     | Stress ≥ 7 pendant au moins 30 % des jours                                                                                           | 8        |
| `NAP_LONG`        | Siestes de plus de 30 min pendant au moins 30 % des jours : raccourcir les siestes                                                   | 9        |
| `LATENCY_HIGH`    | Temps moyen d'endormissement > 30 min                                                                                                | 10       |
| `AWAKENINGS_HIGH` | Moyenne de 3 réveils ou plus par nuit                                                                                                | 11       |
| `EXERCISE_LOW`    | Moins de 20 min d'exercice pendant au moins 50 % des jours                                                                           | 12       |
| `QUALITY_LOW`     | Qualité subjective moyenne ≤ 5                                                                                                       | 13       |
| `DUR_LONG`        | Durée réelle moyenne ≥ objectif + 90 min                                                                                             | 14       |
| `GOOD_SLEEP`      | Score de Sommeil moyen ≥ 80 : message d'encouragement (affiché en premier)                                                           | 0        |
| `DATA_FEW`        | Moins de 3 nuits scorées : inviter à saisir plus de nuits pour obtenir des conseils utiles                                           | —        |

Règles de production :

- Au plus **5 recommandations** par rapport, dans l'ordre de priorité (le chiffre le plus bas d'abord). `GOOD_SLEEP` compte dans les 5.
- `RecommendationsJson` stocke une liste d'objets `{ code, priority, params }` (par exemple la valeur mesurée et le seuil), **jamais le texte**. Le texte est résolu au moment de l'affichage ou du PDF avec la clé `.resx` `Reco.<CODE>` dans la langue de l'utilisateur (FR, EN, ES, section 12). Un rapport peut ainsi être régénéré dans une autre langue.
- Les textes sont bienveillants, concrets (une action simple) et **ne posent jamais de diagnostic** : aucun nom de trouble ou de maladie. Les textes sensibles (`DUR_SHORT`, `DUR_LONG`, `AWAKENINGS_HIGH`, `QUALITY_LOW`) rappellent de consulter un professionnel de la santé en cas de préoccupation persistante.
- L'avertissement « informatif, non médical » (section 1) accompagne toujours la liste.
- Les mêmes entrées donnent toujours les mêmes recommandations (règles déterministes, pas d'IA).

### 8.2 Stockage des PDF

| Sujet                 | Règle                                                                                                                                                                                                                                                    |
| --------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Emplacement           | Volume Docker `sleeptrack-reports` monté sur le dossier `Storage:ReportsPath` (architecture, section 5). Jamais dans le dépôt ni dans l'image                                                                                                            |
| Nom de fichier        | `{userId}/{guid}.pdf`. Le GUID est généré avant la création du `Report`                                                                                                                                                                                  |
| `PdfPath`             | Chemin **relatif** à `Storage:ReportsPath`, jamais absolu (le dossier peut changer d'une instance à l'autre)                                                                                                                                             |
| Téléchargement        | Via un contrôleur : vérifie que le rapport appartient à l'utilisateur connecté, reconstruit le chemin complet et s'assure qu'il reste dans le dossier des rapports (pas de traversée de répertoire). Pas de service de fichiers statiques sur ce dossier |
| Échec avant débit     | Le fichier PDF est supprimé (section 6.3, étape 5)                                                                                                                                                                                                       |
| Fichier manquant      | Si le volume a été perdu, le PDF est régénéré à partir de `ScoresJson` (dont `aiSummary`) et `RecommendationsJson`, sans nouveau débit                                                                                                                   |
| Suppression de compte | Les fichiers de l'utilisateur sont supprimés après le _commit_ (section 11.3)                                                                                                                                                                            |
| Sauvegarde            | Le volume est sauvegardé avec la base de données                                                                                                                                                                                                         |

### 8.3 Limitation d'abus

La génération de rapport coûte cher (IA, PDF, courriel) : les limites s'appliquent **avant** toute opération coûteuse. Elles utilisent le middleware de limitation de débit d'ASP.NET Core. Toutes les valeurs sont dans la configuration (pas dans le code). Un dépassement renvoie une réponse 429 avec un message localisé et l'attente avant de réessayer.

| Action                                | Limite proposée                                                                                       | Clé de partition                |
| ------------------------------------- | ----------------------------------------------------------------------------------------------------- | ------------------------------- |
| Connexion                             | 5 requêtes par minute, en plus du verrouillage du compte d'Identity (5 échecs, 15 minutes)            | Adresse IP                      |
| Inscription                           | 3 par heure                                                                                           | Adresse IP                      |
| Génération de rapport                 | 5 par minute et 20 par jour                                                                           | Utilisateur                     |
| Génération simultanée                 | 1 à la fois : une nouvelle demande est refusée tant qu'une génération de cet utilisateur est en cours | Utilisateur                     |
| Plage d'un rapport                    | 366 jours au maximum                                                                                  | Validation (section 8, étape 1) |
| Renvoi du courriel d'un rapport       | 3 par heure et par rapport                                                                            | Utilisateur et rapport          |
| Création d'une session d'achat Stripe | 5 par heure                                                                                           | Utilisateur                     |

Remarques :

- Pour les routes privées, la partition est l'identifiant de l'utilisateur ; pour la connexion et l'inscription, c'est l'adresse IP, lue correctement derrière le proxy (`ForwardedHeaders`, architecture section 5).
- La limite « une génération à la fois » réduit les doubles clics et les abus. La sécurité financière reste garantie par la transaction courte du débit (section 6.3).
- Ces limites s'appliquent aux contrôleurs MVC et, plus tard, aux contrôleurs API.

---

## 9. Assistance IA

| Aspect                    | Règle                                                                                                                                  |
| ------------------------- | -------------------------------------------------------------------------------------------------------------------------------------- |
| Rôle                      | Produire un **résumé ou une recommandation narrative** à partir de résultats **déjà calculés**                                         |
| Interdit                  | Calculer ou modifier un score                                                                                                          |
| Données envoyées          | Scores, composantes, tendances, recommandations par règles. Jamais le courriel, la date de naissance ni les notes libres               |
| Consigne (prompt système) | Ton bienveillant, ne jamais poser de diagnostic ni nommer de maladie, conseiller de consulter un professionnel en cas de préoccupation |
| Langue                    | Celle de l'interface de l'utilisateur (FR, EN ou ES)                                                                                   |
| Échec ou délai dépassé    | Le rapport est généré sans résumé IA (repli sur les recommandations par règles). Pas de blocage, pas de crédit perdu                   |
| Sécurité                  | Clé d'API dans les variables d'environnement, délai d'attente et limite de longueur de la réponse                                      |

---

## 10. Contenu public et administration

| Fonction                 | Règle métier                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
| ------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Articles                 | Slug unique, généré à partir du titre. Seuls les articles dont `PublishedAt` ≤ maintenant sont visibles du public. Filtres par type et par tag                                                                                                                                                                                                                                                                                                                                                                                               |
| Equipment                | Tri par `DisplayOrder`. Liens d'affiliation ouverts avec `rel="sponsored noopener"`, mention claire de l'affiliation                                                                                                                                                                                                                                                                                                                                                                                                                         |
| Administration           | CRUD protégé par le rôle `Administrator`. Un administrateur peut consulter rapports et crédits, mais l'accès est journalisé                                                                                                                                                                                                                                                                                                                                                                                                                  |
| Gestion des utilisateurs | Le cahier donne à l'administrateur la gestion des utilisateurs : liste avec recherche, consultation du profil, du solde et de l'historique de crédits (lecture seule), verrouillage/déverrouillage d'un compte, attribution du rôle. L'administrateur ne modifie jamais les scores, les entrées de sommeil ni les crédits d'un utilisateur. Chaque consultation de rapports ou de crédits est journalisée. Le compte système « utilisateur supprimé » (section 11.3) n'apparaît pas dans la liste et ne peut être ni déverrouillé ni modifié |
| Journal d'accès admin    | **Extension au modèle client** : table `AuditLog` (`Id`, `AdminUserId`, `Action`, `TargetUserId`, `CreatedAt`). Elle ne remplace ni ne modifie aucune entité du client. À présenter au client et à documenter dans le backlog                                                                                                                                                                                                                                                                                                                |

---

## 11. Données personnelles : consentement, export et suppression de compte

Les données de sommeil sont sensibles . Les règles de détail ci-dessous sont .

### 11.1 Consentement

- À l'inscription, une case à cocher (non cochée par défaut) demande le consentement au traitement des données de sommeil. Le texte indique clairement les données collectées, leur usage et l'absence de diagnostic médical.
- Le consentement (oui/non et date) est conservé. Sans consentement, l'inscription est refusée.
- Le résumé IA n'envoie que des résultats calculés (voir section 9). L'utilisateur en est informé dans le texte du consentement.

### 11.2 Export des données

- Depuis son profil, l'utilisateur télécharge un fichier JSON (ou ZIP) contenant : profil, `SleepEntry`, `HabitEntry`, `SleepScore`, `Report` (avec les PDF), `CreditTransaction` et `Order`.
- L'export ne contient que les données de l'utilisateur connecté. Il est généré à la demande, jamais conservé sur le serveur.

### 11.3 Suppression de compte

L'utilisateur confirme par son mot de passe (et 2FA si activée). Dans une seule transaction :

| Donnée                                                   | Traitement                                                                                                                                                                                                                              |
| -------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `SleepEntry`, `HabitEntry`, `SleepScore`                 | Supprimées                                                                                                                                                                                                                              |
| `Report`                                                 | Supprimés, et les fichiers PDF sur disque (`PdfPath`) sont supprimés après le _commit_                                                                                                                                                  |
| Profil (`User`, Identity)                                | Supprimé                                                                                                                                                                                                                                |
| `CreditTransaction`, `Order`                             | Conservées pour les obligations comptables, mais **anonymisées** : leur `UserId` est remplacé par celui d'un compte système « utilisateur supprimé » (la clé étrangère reste valide) et l'identifiant Stripe client éventuel est retiré |
| `Article` dont l'utilisateur est auteur (administrateur) | Le champ `AuthorUserId` est réattribué à un compte administrateur de la plateforme                                                                                                                                                      |
| `AuditLog`                                               | Conservé, avec l'identifiant de l'utilisateur supprimé anonymisé                                                                                                                                                                        |

**Compte système « utilisateur supprimé ».** Créé par seed de migration avec un identifiant fixe (constante), il n'a aucun mot de passe utilisable, aucun rôle, aucun courriel réel, et son verrouillage (`LockoutEnabled` avec `LockoutEnd` à la date maximale) est permanent : il ne peut jamais se connecter. Il est exclu des listes, des recherches et des statistiques d'administration. Comme il reçoit les `FreeGrant` anonymisés de plusieurs utilisateurs supprimés, l'index unique `(UserId)` de la section 6.2 exclut ce compte dans son filtre (`Type = FreeGrant` et `UserId` différent de l'identifiant du compte système). Les index sur `ReferenceId` ne posent pas de problème : chaque `Order` et chaque `Report` a un identifiant distinct.

Après la suppression, la session est fermée et les groupes SignalR de l'utilisateur sont quittés. Un courriel de confirmation est envoyé à l'ancienne adresse.

### 11.4 Abus : suppression puis réinscription

Sans protection, une personne peut supprimer son compte puis se réinscrire pour recevoir de nouveau 10 crédits gratuits. L'index unique `(UserId)` ne l'empêche pas, car le nouveau compte est un nouvel utilisateur. Mesures proposées (à valider avec le client, point 13 de la section 14) :

1. **Octroi après confirmation du courriel** : le `FreeGrant` est créé quand le courriel est confirmé, pas au moment de la création du compte. Cela évite les comptes jetables avec de fausses adresses.
2. **Limite d'inscription par adresse IP** (section 8.3).
3. **Option, si le client veut une protection plus forte** : conserver à la suppression un **condensé salé (hash)** du courriel dans une table minimale, sans autre donnée, pour refuser un second `FreeGrant` à la même adresse. Cette option conserve une donnée liée à la personne après sa suppression : elle ne doit être retenue qu'avec l'accord du client, une mention dans le texte de consentement et une durée de conservation définie.

Les mesures 1 et 2 sont la base proposée. La mesure 3 reste une décision du client.

---

## 12. Multilinguisme (9 langues)

Utilise les mécanismes de localisation d'ASP.NET Core (`IStringLocalizer`, fichiers `.resx`) .

Le projet a commencé avec FR / EN / ES, puis six langues ont été ajoutées. Les langues livrées sont le **français, l'anglais, l'espagnol, l'arabe, le japonais, le chinois, l'hindi, l'ourdou et le créole haïtien**. Elles sont proposées sous forme de cultures régionales, parce que deux cultures d'une même langue peuvent différer par le format des dates et par la devise : `fr-CA`, `en-CA`, `en-US`, `es-ES`, `ar-MA`, `ja-JP`, `zh-CN`, `hi-IN`, `ur-PK`, `ht-HT`. L'arabe et l'ourdou s'affichent de droite à gauche (`dir="rtl"`), avec des isolants bidirectionnels autour des nombres insérés dans une phrase.

Ajouter une langue : créer `SharedResource.<code>.resx`, ajouter le code dans `TranslatedLanguages`, sa ou ses cultures dans `DefaultCultures` et dans `SelectableCultures` (`Services/LocalizationSetup.cs`), puis une devise dans `Models/Currencies.cs`. Aucune vue n'est à modifier : le sélecteur de langue se construit à partir de cette liste.

| Sujet                    | Règle                                                                                                                                                                                   |
| ------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Langues                  | Neuf langues (liste ci-dessus). Culture par défaut : `fr-CA` (`LocalizationSetup.DefaultCulture`), surchargeable par configuration                                                                                                                      |
| Choix de la langue       | Sélecteur visible dans l'en-tête de toutes les pages                                                                                                                                    |
| Mémorisation             | Cookie de culture pour les visiteurs. Pour un utilisateur connecté, la langue est aussi enregistrée dans son profil (`PreferredLanguage`, champ ajouté à `User`) et prime sur le cookie |
| Ordre de détection       | 1) préférence du profil, 2) cookie, 3) en-tête `Accept-Language`, 4) langue par défaut                                                                                                  |
| Interface                | Libellés, menus, messages de validation et d'erreur, pages Identity                                                                                                                     |
| Formats                  | Dates, heures et nombres suivent la culture (ex. 21:30 / 9:30 PM, virgule ou point décimal)                                                                                             |
| Rapport PDF et courriels | Générés dans la langue de l'utilisateur au moment de la génération                                                                                                                      |
| Recommandations          | Textes dans les `.resx`, dans les neuf langues. Les codes livrés sont préfixés `Advice.` (`Advice.Duration`, `Advice.Routine`, `Advice.Quality`, `Advice.Habits`, `Advice.TrendUp`, `Advice.TrendDown`, `Advice.FewNights`, `Advice.AllGood`) et non `Reco.` comme prévu en section 8.1. Un code à paramètre porte sa valeur après une barre verticale : `Advice.TrendDown\|7,5`                                                                                                               |
| Résumé IA                | Même langue, indiquée dans la consigne envoyée à l'IA                                                                                                                                   |
| Contenu éditorial        | Un article a une langue (champ `Language` ajouté à `Article`). Les articles sont filtrés par langue de l'interface, avec repli sur la langue par défaut                                 |
| Texte manquant           | Si une clé est absente d'une langue, repli sur la culture par défaut (`fr-CA`), sans erreur. **État au livrable :** les trois premières langues ont 693 clés, les six ajoutées en ont 659. Les 34 clés manquantes sont celles des écrans d'administration les plus récents (articles, équipement, suppression de compte) : ces libellés s'affichent donc en français dans ces six langues. Reste à traduire                                                                                           |

---

## 13. Tests prévus

### 13.1 Tests unitaires (scoring et règles)

| Cas                                                         | Attendu                                                      |
| ----------------------------------------------------------- | ------------------------------------------------------------ |
| Même entrée exécutée deux fois                              | Même score (idempotence)                                     |
| Coucher à 23:50 et à 00:10                                  | Écart perçu de 20 min, pas de 23 h 40                        |
| Durée exactement égale à l'objectif                         | 40 points de durée                                           |
| Moins de 3 entrées                                          | Régularité neutre, `insufficientData = true`                 |
| Nombreux réveils                                            | Durée réelle bornée à 0                                      |
| Notes à 1 et à 10                                           | Bornes respectées                                            |
| Nuit de changement d'heure (avec le fuseau passé au moteur) | Temps au lit correct (± 1 h)                                 |
| Coucher 13:00, lever 21:00                                  | Lever le même jour, temps au lit de 8 h                      |
| Coucher 01:00, lever 09:00                                  | Coucher à `Date + 1`, temps au lit de 8 h                    |
| Aucune `HabitEntry`                                         | `HabitScore = null`, jamais 100                              |
| Caféine après l'heure de coucher                            | Pénalité caféine de −20                                      |
| Pénalités maximales dans toutes les habitudes               | `HabitScore` = 10                                            |
| Bornes de validation (section 1.1)                          | Valeurs aux limites acceptées, juste en dehors rejetées      |
| `TargetSleepHours` hors 4-12 ou hors pas de 0,5             | Rejeté                                                       |
| Fuseau inconnu                                              | Rejeté                                                       |
| Règles de recommandations (section 8.1)                     | Mêmes entrées, mêmes codes, au plus 5, bon ordre de priorité |
| Moins de 3 nuits scorées dans la plage                      | Seulement `DATA_FEW`                                         |

### 13.2 Tests d'intégration (parcours critiques)

| Cas                                                                                   | Attendu                                                                                                           |
| ------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| Inscription (puis confirmation du courriel, section 11.4)                             | Compte créé, exactement 10 crédits (`FreeGrant`), consentement enregistré                                         |
| Deux inscriptions simultanées pour le même compte                                     | Un seul `FreeGrant` (index unique)                                                                                |
| Suppression de compte puis réinscription avec le même courriel                        | Mesures de la section 11.4 appliquées (octroi après confirmation, limite par IP)                                  |
| Modification d'une `SleepEntry` ancienne                                              | Scores de `D` à `D + 13` et `HabitScore` de `D` recalculés                                                        |
| Changement de `Date` d'une `SleepEntry`                                               | Scores recalculés pour l'ancienne et la nouvelle fenêtre, rejet si la nouvelle date est occupée                   |
| Suppression d'une `SleepEntry`                                                        | `SleepScore` de `D` supprimé, `D + 1` à `D + 13` recalculés                                                       |
| Modification d'une `HabitEntry`                                                       | Seul le `HabitScore` de `D` change                                                                                |
| Suppression d'une `HabitEntry`                                                        | `HabitScore = null`                                                                                               |
| Changement de `TargetSleepHours` ou de `Timezone`                                     | Tous les scores de l'utilisateur recalculés, un seul message SignalR                                              |
| Génération de rapport avec solde 0                                                    | Refus, aucun `Report`, aucune transaction                                                                         |
| Génération de rapport qui échoue                                                      | Aucun crédit débité, aucun `Report` créé                                                                          |
| Génération de rapport réussie                                                         | 1 crédit débité, `Report` créé, `ReferenceId` = `Report.Id`, PDF sous un nom GUID dans le volume                  |
| Deux dépenses simultanées avec 1 crédit                                               | Une seule est validée, l'autre est refusée                                                                        |
| Deux demandes de génération simultanées du même utilisateur                           | La seconde est refusée par la limite de génération simultanée                                                     |
| Plus de 5 générations en une minute                                                   | 429 localisé, aucun crédit débité pour les demandes refusées                                                      |
| Plage de rapport de plus de 366 jours                                                 | Refusée                                                                                                           |
| Solde avec deux transactions au même horodatage                                       | Le solde suit l'`Id` le plus élevé                                                                                |
| Webhook Stripe reçu deux fois (même en parallèle)                                     | Crédits accordés une seule fois                                                                                   |
| Webhook `checkout.session.completed` avec `payment_status` différent de `paid`        | Aucun crédit, `Order` reste `Pending`                                                                             |
| Webhook avec signature invalide                                                       | Rejeté, aucun crédit                                                                                              |
| Session Stripe expirée                                                                | `Order` à `Cancelled`, aucun crédit                                                                               |
| Paiement asynchrone en échec                                                          | `Order` à `Failed`, aucun crédit                                                                                  |
| Les trois index uniques filtrés (`FreeGrant`, `Purchase`, `Spend`)                    | Un doublon est rejeté (à rejouer après la migration vers PostgreSQL)                                              |
| Accès admin aux rapports ou crédits d'un utilisateur                                  | Ligne ajoutée dans `AuditLog`                                                                                     |
| Utilisateur A tente de lire un rapport de B                                           | Refusé                                                                                                            |
| Téléchargement avec un chemin de PDF falsifié (`../`)                                 | Refusé                                                                                                            |
| Suppression de compte                                                                 | Données supprimées, PDF effacés, transactions anonymisées vers le compte système                                  |
| Connexion au compte système « utilisateur supprimé »                                  | Impossible                                                                                                        |
| Changement de langue                                                                  | Interface, PDF et courriel suivent la langue choisie                                                              |
| Redémarrage du conteneur                                                              | Les cookies, jetons de réinitialisation et jetons 2FA déjà émis restent valides (clés Data Protection persistées) |
| Appel du hub ou de l'API depuis l'origine React autorisée / une origine non autorisée | Accepté / refusé par CORS                                                                                         |
| Résolution d'un fuseau IANA dans le conteneur                                         | Réussie (`tzdata` présent)                                                                                        |

---

## 14. Points à valider avec le client

1. Barème exact du score de durée (section 2.4), dont le fait de pénaliser aussi le sur-sommeil (écart absolu).
2. Formules d'efficacité et de régularité, et seuils (2.5 et 2.6).
3. Comportement avec peu de données de régularité (2.6) et cas d'un lever autour de midi.
4. Définition de `Date` pour une nuit qui passe minuit, règle du lever (travail de nuit, sommeil de jour) et traitement du changement d'heure (section 1).
5. Règles précises du score d'habitudes (section 3), dont `HabitScore = null` sans `HabitEntry`, rattachement des habitudes à la nuit du même `Date` et traitement de la caféine prise après le coucher.
6. Confirmer qu'aucun crédit n'est débité si la génération du rapport échoue (6.3).
7. Table `AuditLog` pour le journal des accès administrateur (section 10), extension au modèle client.
8. Règles de conservation et d'anonymisation à la suppression de compte (section 11), dont le filtre de l'index unique `FreeGrant` qui exclut le compte système.
9. Champs et contraintes ajoutés au modèle client : `PreferredLanguage` et consentement sur `User` (sections 11 et 12), `Language` sur `Article` (section 12), `HabitScore` nullable sur `SleepScore` (section 3), index uniques filtrés sur `CreditTransaction` et `Order` (sections 6.2 et 7), la table `AuditLog` (point 7) et le compte système « utilisateur supprimé » créé par seed de migration et verrouillé en permanence (section 11.3).
10. Gestion des utilisateurs par l'administrateur : actions permises et limites (section 10).
11. Bornes de validation des champs de `SleepEntry`, `HabitEntry` et du profil (section 1.1), dont l'âge minimal de 14 ans.
12. Règles de `TargetSleepHours` (4 à 12 h, pas de 0,5) et de `Timezone`, et recalcul de tout l'historique quand l'un des deux change (section 1.2).
13. Prévention du contournement des 10 crédits gratuits par suppression puis réinscription : octroi après confirmation du courriel, limite par IP, et option de conserver un condensé salé du courriel (section 11.4).
14. Catalogue de recommandations par règles : seuils, priorités, maximum de 5 par rapport, et textes FR/EN/ES (section 8.1).
15. Limites de débit proposées, dont la plage maximale d'un rapport de 366 jours et la génération d'un seul rapport à la fois (section 8.3).

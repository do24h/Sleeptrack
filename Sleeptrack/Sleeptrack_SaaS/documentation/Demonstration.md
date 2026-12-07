# Script de la démonstration — Sleeptrack

US-68 · Phase 10 · Version du 6 décembre 2026

Ce document sert à **répéter** la démonstration, pas seulement à la lire le jour
même. Il donne l'ordre de passage, le minutage, ce que chacune dit, et un plan B
pour chaque étape qui peut échouer en direct.

Durée visée : **20 minutes**, questions non comprises. Une version courte de
12 minutes est indiquée à la fin.

---

## 1. Préparation — la veille

À faire une fois, sur le poste qui servira à la démo.

| # | Étape | Vérification |
| - | ----- | ------------ |
| 1 | `git switch MainTemp` puis `git pull` | La branche est à jour |
| 2 | `dotnet ef database update` | Aucune migration en attente. Une migration oubliée donne `Invalid column name` en pleine démo |
| 3 | `Ctrl+Shift+B` dans Visual Studio | Les vues Razor sont compilées à la génération : sans build, les derniers `.cshtml` ne sont pas pris |
| 4 | `dotnet test Sleeptrack\Sleeptrack.slnx` | Tous les tests passent — on montrera la sortie |
| 5 | `dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."` | Sinon l'achat tombe sur l'écran simulé |
| 6 | Secrets SMTP, ou décision d'utiliser le journal | Voir l'étape 7 du déroulé |
| 7 | Clé d'IA, ou décision d'utiliser le repli local | Voir l'étape 6 du déroulé |

### Jeu de données de départ

Le compte de démonstration doit avoir **au moins 30 nuits**, sinon les tendances
7 / 30 / 90 jours sont vides et le rapport n'a rien à raconter.

- Un compte membre, créé et confirmé, avec les 30 nuits et une quinzaine de
  journées d'habitudes réparties sur les trois derniers mois.
- Des scores volontairement contrastés : une période à ~55 et une période à ~80,
  pour que la tendance et les recommandations aient quelque chose à dire.
- Le solde de crédits à **2** : assez pour générer un rapport en direct, trop peu
  pour que l'achat paraisse décoratif.
- Un compte administrateur distinct, connecté dans **une deuxième fenêtre du
  navigateur** (fenêtre privée), pour ne pas avoir à se déconnecter en direct.
- Quelques articles publiés et quelques équipements avec lien d'affiliation.

### Le poste

- Navigateur en plein écran, zoom à 100 %, onglets inutiles fermés.
- Les deux fenêtres (membre et admin) ouvertes **avant** de commencer.
- Notifications du système désactivées.
- Une carte de test Stripe sous les yeux : `4242 4242 4242 4242`, date
  d'expiration future quelconque, CVC quelconque.

---

## 2. Déroulé

| Temps | Durée | Sujet | Qui | US |
| ----- | ----- | ----- | --- | -- |
| 0:00 | 1 min | Présentation du produit et de l'équipe | Rose | — |
| 1:00 | 2 min | Accueil public, langue, thème, bannière | Rose, Doha pour l'accueil | 45, 55, 69, 72, 73 |
| 3:00 | 2 min | Inscription, connexion, 2FA, profil | Rose | 09-16, 70 |
| 5:00 | 2 min | Saisie d'une nuit et validation | Doha | 17-21, 56 |
| 7:00 | 1 min | Saisie d'une journée d'habitudes | Yumnah (22-23), Amphy (24-25) | 22-25 |
| 8:00 | 3 min | Tableau de bord, scores, tendances, temps réel | Doha | 26-36 |
| 11:00 | 3 min | Rapport premium : génération, PDF, courriel, résumé | Yumnah | 37-40, 63 |
| 14:00 | 2 min | Crédits et achat Stripe | Yumnah | 42-44 |
| 16:00 | 2 min | Articles, équipement affilié, statistiques | Amphy | 46-48, 75, 76 |
| 18:00 | 1 min 30 | Administration | Amphy, Doha (74), Yumnah (53) | 50-53, 74 |
| 19:30 | 1 min 30 | API, Swagger, JWT, React | Amphy (57-58), Rose (61-62), Doha (59-60) | 57-62 |
| 21:00 | 1 min | Tests, accessibilité, CI/CD, Docker | Doha (64), Rose (65), Amphy (66-67) | 64-67 |
| 22:00 | — | Questions | Tout le monde | — |

Le tableau dépasse les 20 minutes visées d'environ deux minutes : c'est la marge
d'usure normale. Si la répétition dépasse 24 minutes, couper dans l'ordre
indiqué à la section 5.

---

## 3. Ce que chacune montre

### 1:00 — Accueil public · Rose

L'accueil, puis le **sélecteur de langue dans l'en-tête**. Passer du français au
japonais : tout change, y compris les formats de date et le prix affiché des
crédits. Passer à l'arabe pour montrer la mise en page de droite à gauche. Puis
le bouton clair / sombre, et revenir au français.

> Phrase utile : « Neuf langues, et la devise suit la langue : ce n'est pas une
> conversion de taux, chaque marché a son prix. »

**Plan B** — si une langue affiche du français à un endroit, l'assumer : les six
langues ajoutées en dernier n'ont pas encore les 34 libellés des écrans
d'administration les plus récents, et le repli sur le français est le
comportement prévu, pas une erreur.

### 3:00 — Compte · Rose

Inscription d'un compte neuf → l'écran de confirmation de courriel. Puis se
connecter avec le compte de démonstration déjà confirmé. Montrer le profil, le
fuseau horaire, et la 2FA activée.

**Plan B** — ne pas attendre le courriel de confirmation en direct. Le compte de
démonstration est déjà confirmé : enchaîner immédiatement.

### 5:00 — Saisie d'une nuit · Doha

Créer une nuit. **Soumettre d'abord le formulaire vide** pour montrer les
messages de validation en rouge, liés aux champs. Puis remplir et enregistrer.
Montrer l'historique, puis la modification et la suppression.

> Phrase utile : « La validation est serveur. Le rouge à l'écran est un confort,
> la règle est en C# et elle est partagée avec l'API. »

### 7:00 — Habitudes · Yumnah et Amphy

Créer une journée d'habitudes (alcool, minutes d'écran avant le coucher, sport,
sieste, niveau de stress).
Montrer qu'un champ laissé vide est refusé, puis enregistrer et montrer
l'historique.

### 8:00 — Tableau de bord · Doha

Le score global et sa décomposition (durée 40, qualité 30, régularité 30), les
tendances 7 / 30 / 90 jours, les graphiques.

**Le moment fort : le temps réel.** Garder le tableau de bord ouvert, modifier
une nuit dans un second onglet, revenir : le score a bougé **sans rechargement**.
C'est SignalR.

**Plan B** — si la mise à jour n'arrive pas, recharger la page et dire que la
valeur recalculée est bien là : le calcul est serveur, la diffusion est un
confort. Ne pas insister plus de dix secondes.

### 11:00 — Rapport premium · Yumnah

Choisir une plage de dates, générer. Montrer que **le solde de crédits baisse
d'un crédit**. Le rapport affiche la décomposition des scores, les
recommandations, et le résumé narratif.

> Phrase utile : « L'IA ne calcule aucun score. Elle reçoit des nombres déjà
> calculés et les reformule. Si l'appel échoue, le rapport reste valide, le
> résumé est simplement composé localement et annoncé comme tel. »

Puis **Télécharger le PDF** — l'ouvrir pour montrer qu'il est bien formé — et
**Envoyer par courriel**.

**Plan B** — sans SMTP configuré, le courriel est écrit dans le journal de la
console en développement. Si c'est le cas, montrer la ligne du journal et le dire
franchement : « en développement, le courriel part dans le journal plutôt que
d'échouer ». Avoir la console visible dans un coin de l'écran.

### 14:00 — Crédits et Stripe · Yumnah

La page des crédits : solde, historique des transactions, historique des
commandes. Lancer un achat : la page Stripe Checkout s'ouvre, payer avec
`4242 4242 4242 4242`, puis le retour sur Sleeptrack et **le solde augmenté de
30 crédits**.

> À dire, parce que la question viendra : « La page de retour ne croit pas la
> redirection sur parole, elle redemande à Stripe l'état de la session. Le
> webhook, qui rendrait l'attribution indépendante du navigateur, est documenté
> et reste à faire. »

**Plan B** — si Stripe ne répond pas, l'écran d'achat simulé fait exactement le
même parcours sans clé configurée. Le dire et continuer.

### 16:00 — Contenu public · Amphy

Les articles avec leurs filtres, le détail d'un article, l'équipement avec les
liens d'affiliation. Puis les statistiques de lectures et de clics côté admin.

### 18:00 — Administration · Amphy

Le tableau de bord administrateur, la gestion des utilisateurs, des articles, de
l'équipement, et la vue des rapports et crédits.

> Montrer qu'un membre ne peut pas atteindre `/admin` : coller l'adresse dans la
> fenêtre du membre et obtenir le refus.

### 19:30 — API et React · Amphy, Rose et Doha

Swagger en développement, un appel authentifié par JWT, et les composants React
du tableau de bord.

**Plan B** — si l'autorisation Swagger prend du temps, montrer un appel déjà
exécuté plutôt que de refaire le flux OAuth en direct.

### 21:00 — Qualité et livraison · Doha, Rose et Amphy

La sortie verte de `dotnet test`, le pipeline GitLab sur la dernière demande de
fusion, et le `Dockerfile`. Rose montre l'accessibilité : navigation d'un
formulaire au clavier seul, focus visible, et un message d'erreur lié à son champ
par `aria-describedby`. Dire en une phrase ce qui reste : pas d'étape de
construction d'image ni de déploiement dans le pipeline.

---

## 4. Ce qu'on assume

Une démonstration honnête vaut mieux qu'une démonstration qui esquive. Trois
écarts sont connus, documentés, et dits en une phrase chacun si la question
vient :

1. **Pas de webhook Stripe.** Les crédits sont accordés au retour du navigateur
   après vérification auprès de Stripe. Conséquence : onglet fermé après le
   paiement = crédits en attente. Documenté en conception métier, section 7.
2. **34 libellés d'administration non traduits** dans les six dernières langues.
   Repli sur le français, sans erreur.
3. **Pas de limitation de débit ni d'`AuditLog`.** Prévus en architecture
   section 4, non réalisés. Listés en architecture section 6.

---

## 5. Version courte — 12 minutes

Si le temps est réduit, garder le fil « une nuit saisie devient un rapport
payé » et couper dans cet ordre :

1. Supprimer l'inscription en direct (3:00) — se connecter directement. **−2 min**
2. Supprimer la modification et la suppression d'une nuit (5:00). **−1 min**
3. Supprimer React et Swagger (19:30), les mentionner à l'oral. **−1 min 30**
4. Réduire les articles et l'équipement à une seule page (16:00). **−1 min**
5. Réduire l'administration au refus d'accès et au tableau de bord (18:00). **−1 min**

Ce qui ne se coupe jamais : la validation en rouge, le temps réel, le rapport
avec son PDF, et l'achat de crédits. Ce sont les quatre choses qui prouvent que
l'application fonctionne de bout en bout.

---

## 6. Répétitions

| Répétition | Quand | Objectif |
| ---------- | ----- | -------- |
| 1 | — | Chacune seule, sur sa partie, chronomètre en main |
| 2 | — | Ensemble, sans interruption, pour mesurer le total et les transitions |
| 3 | La veille | Sur le poste et le réseau de la démo, avec le jeu de données final |

À vérifier à chaque répétition : le total tient dans le temps imparti, les
transitions entre les personnes sont nettes, et chaque plan B a été essayé au
moins une fois — un plan B jamais testé n'est pas un plan B.

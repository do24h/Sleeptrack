# SleepTrack mobile

Première version React Native avec Expo pour Android et iOS. L’app permet de se
connecter avec un compte membre, de consulter les dernières nuits, habitudes et
scores, et de saisir une nuit ou une journée d’habitudes.

## Configuration

### Serveur partagé pour l’équipe

Déployez le serveur SleepTrack de cette branche avec une base SQL Server et
une adresse HTTPS dont le certificat est reconnu par Android et iOS. Sur le
serveur, définissez `IdentityServer__Authority` avec cette adresse. Dans chaque
copie de l’app, renseignez la même adresse dans `EXPO_PUBLIC_SLEEPTRACK_URL`
avant de lancer ou de générer le build. Cette variable contient une URL publique.
Les identifiants de la base restent dans la configuration du serveur.

Pour la démo de l’équipe, l’adresse prévue est
`https://sleeptrack-demo.vercel.app`. Le déploiement doit inclure le client
IdentityServer `sleeptrack-mobile` de cette branche avant de générer l’app
avec cette adresse.

Chaque personne peut ensuite créer son compte sur le site partagé et se
connecter dans l’app. Consultez le [guide Docker du dépôt](../../README.md)
pour la configuration du serveur.

### Test de développement

1. Démarre le serveur SleepTrack depuis cette branche avec une base SQL Server
   migrée. Utilise une adresse HTTPS avec un certificat reconnu par le téléphone
   ou l’émulateur. Renseigne la même origine dans `IdentityServer__Authority`
   côté serveur et dans `EXPO_PUBLIC_SLEEPTRACK_URL` côté mobile.
2. Dans ce dossier, copie `.env.example` vers `.env` et remplace l’adresse
   d’exemple. Sur un téléphone, `localhost` désigne le téléphone lui-même.
3. Installe les dépendances et lance une version de développement.

```sh
npm ci
npm run android
```

Pour iOS, utilise `npm run ios` sur un Mac avec Xcode. Après l’installation
du build de développement, `npm start` relance le serveur Expo. Expo Go ne
gère pas le lien de retour utilisé ici pour la connexion.

La connexion passe par le navigateur et revient dans l’app via
`com.sleeptrack.mobile://auth`. Le client IdentityServer `sleeptrack-mobile`
utilise le flux Authorization Code avec PKCE. Le mot de passe est saisi sur
SleepTrack et le jeton de session reste en mémoire dans l’app.

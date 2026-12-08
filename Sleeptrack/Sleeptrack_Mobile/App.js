import { createContext, useContext, useEffect, useState } from 'react';
import {
    ActivityIndicator, KeyboardAvoidingView, Platform, Pressable, ScrollView,
    StatusBar, StyleSheet, Text, TextInput, View, useColorScheme
} from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { AuthRequest, exchangeCodeAsync, fetchDiscoveryAsync, ResponseType } from 'expo-auth-session';
import * as WebBrowser from 'expo-web-browser';
import { getServerUrl, journalRequest } from './api';
import { forms, initialDraft, journalPayload } from './journal';

const clientId = 'sleeptrack-mobile';
const redirectUri = 'com.sleeptrack.mobile://auth';
const server = getServerUrl(process.env.EXPO_PUBLIC_SLEEPTRACK_URL);
const authorization = { clientId, redirectUri, responseType: ResponseType.Code, usePKCE: true,
    scopes: ['openid', 'sleeptrack.api'], extraParams: { prompt: 'login' } };
const dateFormatter = new Intl.DateTimeFormat('fr-CA', { dateStyle: 'medium', timeZone: 'UTC' });
const formatDate = value => dateFormatter.format(new Date(value.slice(0, 10) + 'T00:00:00Z'));

WebBrowser.maybeCompleteAuthSession();

const ThemeContext = createContext(null);

export default function App() {
    const [token, setToken] = useState(null);
    const [message, setMessage] = useState('');
    const systemTheme = useColorScheme();
    const [theme, setTheme] = useState(null);
    const dark = (theme ?? systemTheme) === 'dark';
    const currentTheme = dark ? darkTheme : lightTheme;
    const { styles } = currentTheme;

    function expire() {
        setMessage('Ta session a expiré. Reconnecte-toi pour continuer.');
        setToken(null);
    }

    useEffect(() => {
        if (!token?.expiresIn) return;
        const timeout = setTimeout(expire, token.expiresIn * 1000);
        return () => clearTimeout(timeout);
    }, [token]);

    return (
        <SafeAreaProvider>
            <ThemeContext.Provider value={currentTheme}>
                <SafeAreaView style={styles.safe}>
                    <StatusBar barStyle={dark ? 'light-content' : 'dark-content'} />
                    <KeyboardAvoidingView style={styles.safe} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
                        <ScrollView contentContainerStyle={styles.page} keyboardShouldPersistTaps="handled">
                            <View style={styles.header}>
                                <View accessible={false} style={styles.logoMoon}>
                                    <View style={styles.logoMoonCutout} />
                                </View>
                                <Text style={styles.wordmark}>SleepTrack</Text>
                                <Pressable accessibilityRole="button"
                                    accessibilityLabel={dark ? 'Passer au thème clair' : 'Passer au thème sombre'}
                                    style={({ pressed }) => [styles.themeButton, pressed && styles.faded]}
                                    onPress={() => setTheme(dark ? 'light' : 'dark')}>
                                    <Text style={styles.themeIcon}>{dark ? '☀' : '☾'}</Text>
                                    <Text style={styles.themeLabel}>{dark ? 'Clair' : 'Sombre'}</Text>
                                </Pressable>
                            </View>
                            {token ? (
                                <Dashboard token={token.accessToken} onExpired={expire} onSignOut={() => {
                                    setMessage('');
                                    setToken(null);
                                }} />
                            ) : (
                                <Home message={message} onSignIn={setToken} />
                            )}
                        </ScrollView>
                    </KeyboardAvoidingView>
                </SafeAreaView>
            </ThemeContext.Provider>
        </SafeAreaProvider>
    );
}

function Home({ message, onSignIn }) {
    const { styles } = useContext(ThemeContext);
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);

    async function signIn() {
        if (busy) return;
        if (!server || server === 'https://sleeptrack.example.com') {
            setError('Indique l’adresse HTTPS de ton serveur SleepTrack dans le fichier .env.');
            return;
        }
        setBusy(true);
        setError('');
        try {
            const discovery = await getDiscovery();
            const request = new AuthRequest(authorization);
            const response = await request.promptAsync(discovery);
            if (response.type === 'error') throw new Error('SleepTrack a refusé la demande de connexion.');
            if (response.type !== 'success') {
                setError('La connexion a été interrompue. Relance-la depuis SleepTrack pour revenir dans l’app.');
                return;
            }
            const session = await exchangeCodeAsync({
                clientId, redirectUri, code: response.params.code,
                extraParams: { code_verifier: request.codeVerifier }
            }, discovery);
            onSignIn(session);
        } catch (problem) {
            setError(problem.message || 'La connexion a échoué. Réessaie.');
        } finally {
            setBusy(false);
        }
    }

    return (
        <>
            <View style={styles.hero}>
                <View importantForAccessibility="no-hide-descendants" style={styles.sky}>
                    <View style={styles.outerOrbit} />
                    <View style={styles.orbit}>
                        <View style={styles.heroMoon}>
                            <View style={styles.heroMoonCutout} />
                        </View>
                    </View>
                    <View style={[styles.star, { top: 30, left: '19%' }]} />
                    <View style={[styles.star, { top: 56, right: '17%' }]} />
                    <View style={[styles.star, { bottom: 18, left: '30%' }]} />
                    <View style={[styles.star, { bottom: 34, right: '25%' }]} />
                </View>
                <Text accessibilityRole="header" style={styles.heroTitle}>
                    Dormez mieux, comprenez pourquoi.
                </Text>
                <Text style={styles.heroText}>
                    Notez vos nuits et vos habitudes pour suivre l’évolution de votre sommeil.
                </Text>
                <Action label={busy ? 'Connexion…' : 'Se connecter'} onPress={signIn} disabled={busy} />
            </View>
            <ErrorMessage value={error || message} />
            <View style={styles.card}>
                <Text accessibilityRole="header" style={styles.subtitle}>Votre journal de sommeil</Text>
                <Text style={styles.muted}>
                    Retrouvez vos dernières nuits, vos habitudes et votre score de sommeil au même endroit.
                </Text>
            </View>
        </>
    );
}

async function getDiscovery() {
    let timeout;
    try {
        return await Promise.race([
            fetchDiscoveryAsync(server),
            new Promise((_, reject) => { timeout = setTimeout(reject, 8000); })
        ]);
    } catch {
        throw new Error('Serveur SleepTrack inaccessible. Vérifie son adresse HTTPS et ouvre-la dans le navigateur de ton appareil.');
    } finally {
        clearTimeout(timeout);
    }
}

function Dashboard({ token, onExpired, onSignOut }) {
    const { styles, colors } = useContext(ThemeContext);
    const [dashboard, setDashboard] = useState(null);
    const [entry, setEntry] = useState(null);
    const [error, setError] = useState('');
    const [version, setVersion] = useState(0);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        const controller = new AbortController();
        const get = path => journalRequest(server, token, path, { signal: controller.signal });
        setLoading(true);
        setError('');
        Promise.all([get('scores?limit=1'), get('sleep?limit=5'), get('habits?limit=5')])
            .then(([scores, nights, habits]) => {
                if (!controller.signal.aborted) setDashboard({ score: scores[0], nights, habits });
            }).catch(problem => {
                if (controller.signal.aborted) return;
                if (problem.status === 401) onExpired();
                else setError(problem.message);
            }).finally(() => {
                if (!controller.signal.aborted) setLoading(false);
            });
        return () => controller.abort();
    }, [token, version]);

    if (entry) {
        return <EntryForm kind={entry} token={token} onExpired={onExpired} onCancel={() => setEntry(null)}
            onSaved={() => { setEntry(null); setVersion(value => value + 1); }} />;
    }

    return (
        <>
            <View style={styles.dashboardHeader}>
                <Text accessibilityRole="header" style={styles.dashboardTitle}>Tableau de bord</Text>
                <View style={styles.actions}>
                    {dashboard && (
                        <>
                            <Action label="+ Ajouter une nuit" onPress={() => setEntry('sleep')} toolbar />
                            <Action label="+ Ajouter une journée" onPress={() => setEntry('habits')} toolbar />
                        </>
                    )}
                    <Action label="Actualiser" onPress={() => setVersion(value => value + 1)}
                        disabled={loading} secondary toolbar />
                    <Action label="Déconnexion" onPress={onSignOut} secondary toolbar />
                </View>
            </View>
            <ErrorMessage value={error} />
            {loading && <ActivityIndicator accessibilityLabel="Chargement du journal" color={colors.highlight} />}
            {dashboard && (
                <>
                    <View style={styles.scoreCard}>
                        <Text style={styles.scoreLabel}>Dernier score de sommeil</Text>
                        {dashboard.score
                            ? <><Text style={styles.score}>{Math.round(dashboard.score.totalScore)} / 100</Text>
                                <Text style={styles.scoreLabel}>{formatDate(dashboard.score.date)}</Text></>
                            : <Text style={styles.scoreLabel}>Ajoute une nuit pour voir ton score.</Text>}
                    </View>
                    <Recent title="Dernières nuits" items={dashboard.nights}
                        detail={item => `Qualité du sommeil · ${item.qualityRating}/10`} />
                    <Recent title="Dernières habitudes" items={dashboard.habits}
                        detail={item => `Stress · ${item.stressLevel}/10`} />
                </>
            )}
        </>
    );
}

function Recent({ title, items, detail }) {
    const { styles } = useContext(ThemeContext);
    return (
        <View style={styles.card}>
            <Text accessibilityRole="header" style={styles.subtitle}>{title}</Text>
            {items.length === 0 && <Text style={styles.muted}>Aucune entrée.</Text>}
            {items.map(item => (
                <View key={item.id} style={styles.item}>
                    <Text style={styles.label}>{formatDate(item.date)}</Text>
                    <Text style={styles.muted}>{detail(item)}</Text>
                </View>
            ))}
        </View>
    );
}

function EntryForm({ kind, token, onCancel, onSaved, onExpired }) {
    const { styles, colors } = useContext(ThemeContext);
    const [draft, setDraft] = useState(() => initialDraft(kind));
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);

    function update(key, value) {
        setDraft(previous => ({ ...previous, [key]: value }));
    }

    async function save() {
        if (busy) return;
        setError('');
        try {
            const body = journalPayload(kind, draft);
            setBusy(true);
            await journalRequest(server, token, kind, { body });
            onSaved();
        } catch (problem) {
            if (problem.status === 401) onExpired();
            else setError(problem.message);
        } finally {
            setBusy(false);
        }
    }

    return (
        <View style={styles.card}>
            <Text accessibilityRole="header" style={styles.title}>{forms[kind].title}</Text>
            <ErrorMessage value={error} />
            {forms[kind].fields.map(field => (
                <View key={field.key} style={styles.field}>
                    <Text style={styles.label}>{field.label}</Text>
                    <TextInput accessibilityLabel={field.label} value={draft[field.key]}
                        onChangeText={value => update(field.key, value)} editable={!busy}
                        keyboardType={field.type ? 'default' : 'number-pad'}
                        placeholder={field.format ?? `${field.min}–${field.max}`}
                        placeholderTextColor={colors.muted} style={styles.input} />
                </View>
            ))}
            <View style={styles.field}>
                <Text style={styles.label}>Notes (facultatif)</Text>
                <TextInput accessibilityLabel="Notes" value={draft.notes} onChangeText={value => update('notes', value)}
                    multiline maxLength={1000} editable={!busy} style={[styles.input, styles.notes]} />
            </View>
            <View style={styles.actions}>
                <Action label={busy ? 'Enregistrement…' : 'Enregistrer'} onPress={save} disabled={busy} />
                <Action label="Annuler" onPress={onCancel} disabled={busy} secondary />
            </View>
        </View>
    );
}

function ErrorMessage({ value }) {
    const { styles } = useContext(ThemeContext);
    return value ? <Text accessibilityRole="alert" style={styles.error}>{value}</Text> : null;
}

function Action({ label, onPress, disabled = false, secondary = false, toolbar = false }) {
    const { styles } = useContext(ThemeContext);
    return (
        <Pressable accessibilityRole="button" accessibilityState={{ disabled }} onPress={onPress}
            disabled={disabled} style={({ pressed }) => [styles.button, toolbar && styles.toolbarButton,
                secondary && styles.secondary,
                (disabled || pressed) && styles.faded]}>
            <Text style={[styles.buttonText, secondary && styles.secondaryText]}>{label}</Text>
        </Pressable>
    );
}

const night = { midnight: '#12163a', lavender: '#bdbaf7', dawn: '#ffc58a', dusk: '#2a2f6e' };
const lightTheme = createTheme({
    background: '#f7f4ff', surface: '#ffffff', text: '#171a3d', muted: '#5c607f',
    highlight: night.dusk, line: '#e6e3f7', secondary: '#eceafa', error: '#a02336'
});
const darkTheme = createTheme({
    background: '#0d1030', surface: '#181c47', text: '#eceaff', muted: '#a9acd0',
    highlight: night.lavender, line: '#363d7a', secondary: '#262b63', error: '#ffadb9'
});

function createTheme(palette) {
    const colors = { ...night, ...palette };
    const styles = StyleSheet.create({
        safe: { flex: 1, backgroundColor: colors.background },
        page: { padding: 20, gap: 18, width: '100%', maxWidth: 580, alignSelf: 'center' },
        header: { minHeight: 48, flexDirection: 'row', alignItems: 'center', gap: 10 },
        logoMoon: { width: 22, height: 22, borderRadius: 11, backgroundColor: colors.highlight, overflow: 'hidden' },
        logoMoonCutout: { position: 'absolute', width: 19, height: 19, borderRadius: 10,
            top: -3, right: -4, backgroundColor: colors.background },
        wordmark: { color: colors.text, fontSize: 25, fontWeight: '800', flexShrink: 1 },
        themeButton: { marginLeft: 'auto', minHeight: 44, flexDirection: 'row', alignItems: 'center',
            justifyContent: 'center', gap: 6, paddingHorizontal: 12, borderRadius: 24,
            borderWidth: 1, borderColor: colors.line, backgroundColor: colors.secondary },
        themeIcon: { color: colors.highlight, fontSize: 19 },
        themeLabel: { color: colors.text, fontSize: 13, fontWeight: '700' },
        hero: { backgroundColor: colors.midnight, borderRadius: 28, padding: 22, gap: 16 },
        sky: { height: 152, justifyContent: 'center', alignItems: 'center' },
        outerOrbit: { position: 'absolute', width: 146, height: 146, borderRadius: 73,
            borderWidth: 1, borderColor: '#43477d' },
        orbit: { width: 122, height: 122, borderRadius: 61, borderWidth: 1, borderColor: '#57558e',
            backgroundColor: colors.dusk, alignItems: 'center', justifyContent: 'center' },
        heroMoon: { width: 66, height: 66, borderRadius: 33, backgroundColor: colors.dawn, overflow: 'hidden' },
        heroMoonCutout: { position: 'absolute', width: 59, height: 59, borderRadius: 30,
            top: -8, right: -13, backgroundColor: colors.dusk },
        star: { position: 'absolute', width: 4, height: 4, borderRadius: 2, backgroundColor: colors.lavender },
        heroTitle: { fontSize: 32, fontWeight: '800', letterSpacing: -0.7, color: '#ffffff' },
        heroText: { fontSize: 16, lineHeight: 24, color: '#e3e1ff' },
        card: { padding: 22, borderRadius: 28, backgroundColor: colors.surface, gap: 14, borderWidth: 1, borderColor: colors.line },
        title: { fontSize: 25, fontWeight: '800', color: colors.text, flexShrink: 1 },
        subtitle: { fontSize: 19, fontWeight: '700', color: colors.text },
        muted: { fontSize: 15, color: colors.muted },
        dashboardHeader: { backgroundColor: colors.midnight, borderRadius: 24, padding: 18, gap: 14 },
        dashboardTitle: { color: '#ffffff', fontSize: 25, fontWeight: '800' },
        scoreCard: { padding: 22, borderRadius: 22, backgroundColor: colors.dusk, gap: 8 },
        scoreLabel: { fontSize: 16, color: 'white' },
        score: { fontSize: 38, fontWeight: '800', color: 'white' },
        actions: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
        item: { borderTopWidth: 1, borderTopColor: colors.line, paddingTop: 10, gap: 4 },
        field: { gap: 6 },
        label: { fontSize: 15, color: colors.text, fontWeight: '700' },
        input: { borderWidth: 1, borderColor: colors.line, borderRadius: 12, paddingHorizontal: 12,
            paddingVertical: 10, minHeight: 45, color: colors.text, backgroundColor: colors.background, fontSize: 16 },
        notes: { minHeight: 80, textAlignVertical: 'top' },
        error: { color: colors.error, fontSize: 15 },
        button: { minHeight: 44, paddingHorizontal: 20, paddingVertical: 10, borderRadius: 24,
            backgroundColor: colors.dawn, justifyContent: 'center', alignItems: 'center' },
        secondary: { backgroundColor: colors.secondary },
        toolbarButton: { flexBasis: 136, flexGrow: 1, flexShrink: 1, paddingHorizontal: 12 },
        buttonText: { fontSize: 15, color: colors.midnight, fontWeight: '700', textAlign: 'center' },
        secondaryText: { color: colors.text },
        faded: { opacity: 0.55 }
    });
    return { colors, styles };
}

export function getServerUrl(value) {
    try {
        const url = new URL(value);
        if (url.protocol === 'https:' && !url.username && !url.password &&
            url.pathname === '/' && !url.search && !url.hash) {
            return url.origin;
        }
    } catch {
        return null;
    }
    return null;
}

export class ApiError extends Error {
    constructor(status, message) {
        super(message);
        this.status = status;
    }
}

export async function journalRequest(server, token, path, { signal, body } = {}) {
    async function send(route, headers, json) {
        const response = await fetch(`${server}/api/${route}`, {
            credentials: 'include',
            signal,
            method: json === undefined ? 'GET' : 'POST',
            headers: { Accept: 'application/json', Authorization: `Bearer ${token}`, ...headers },
            body: json === undefined ? undefined : JSON.stringify(json)
        });
        const data = await response.json().catch(() => null);
        if (!response.ok) {
            const validation = Object.values(data?.errors ?? {}).flat().join('\n');
            const message = response.status === 403 ? 'Connecte-toi avec un compte membre.'
                : validation || data?.detail || 'SleepTrack n’a pas pu terminer la demande.';
            throw new ApiError(response.status, message);
        }
        return data;
    }

    if (body === undefined) return send(path);

    const { headerName, requestToken } = await send('antiforgery');
    return send(path, { 'Content-Type': 'application/json', [headerName]: requestToken }, body);
}

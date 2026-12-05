import { getAccessToken } from "./sleeptrack-oidc.js";

const root = document.querySelector("[data-api-auth]");
if (root) {
    const expectedSubject = root.dataset.oidcSubject;
    const getCurrentAccountAccessToken = () => getAccessToken(expectedSubject);
    try {
        const accessToken = await getCurrentAccountAccessToken();
        if (!accessToken)
            throw new Error("The sign-in redirect did not complete.");

        if (window.signalR?.HubConnectionBuilder) {
            const builderPrototype = window.signalR.HubConnectionBuilder.prototype;
            const originalWithUrl = builderPrototype.withUrl;
            builderPrototype.withUrl = function (url, options = {}) {
                const path = new URL(url, window.location.origin).pathname;
                const authenticatedOptions = path.startsWith("/hubs/")
                    ? { ...options, accessTokenFactory: getCurrentAccountAccessToken }
                    : options;
                return originalWithUrl.call(this, url, authenticatedOptions);
            };
        }

        const originalFetch = window.fetch.bind(window);
        window.fetch = async (resource, init = {}) => {
            const requestUrl = resource instanceof Request ? resource.url : resource;
            const url = new URL(requestUrl, document.baseURI);
            if (url.origin !== window.location.origin || !url.pathname.startsWith("/api/"))
                return originalFetch(resource, init);

            const headers = new Headers(init.headers ?? (resource instanceof Request ? resource.headers : undefined));
            headers.set("Authorization", `Bearer ${await getCurrentAccountAccessToken()}`);
            return originalFetch(resource, { ...init, headers });
        };

        const reactScript = document.createElement("script");
        reactScript.src = root.dataset.reactScript;
        reactScript.async = true;
        reactScript.onerror = () => {
            console.error("Sleeptrack React bundle failed to load:", reactScript.src);
            const status = root.querySelector('[role="status"]');
            if (status) status.textContent = root.dataset.authError;
        };
        document.body.append(reactScript);
    } catch (error) {
        console.error("Sleeptrack OIDC/API session initialization failed:", error);
        const status = root.querySelector('[role="status"]');
        if (status) status.textContent = root.dataset.authError;
    }
}

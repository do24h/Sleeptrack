const origin = window.location.origin;
let manager;

export function getUserManager() {
    if (!manager) {
        const oidc = window.oidc;
        if (!oidc?.UserManager || !oidc?.WebStorageStateStore)
            throw new Error("The OIDC browser library did not load.");

        manager = new oidc.UserManager({
            authority: origin,
            client_id: "sleeptrack-react",
            redirect_uri: `${origin}/oidc-callback.html`,
            response_type: "code",
            scope: "openid sleeptrack.api",
            userStore: new oidc.WebStorageStateStore({ store: window.sessionStorage }),
            automaticSilentRenew: false,
            monitorSession: false,
            loadUserInfo: false
        });
    }
    return manager;
}

export async function getAccessToken(expectedSubject) {
    const userManager = getUserManager();
    let user = await userManager.getUser();
    // OIDC user state lives in sessionStorage, which can outlive an MVC logout
    // or account switch. Never reuse a token belonging to a different cookie user.
    if (user && expectedSubject && user.profile?.sub !== expectedSubject) {
        await userManager.removeUser();
        user = null;
    }
    if (user && !user.expired && user.access_token)
        return user.access_token;

    const returnUrl = `${window.location.pathname}${window.location.search}${window.location.hash}`;
    await userManager.signinRedirect({ state: { returnUrl } });
    return null;
}

export function safeReturnUrl(value) {
    return typeof value === "string" && value.startsWith("/") && !value.startsWith("//")
        ? value
        : "/tableau-de-bord";
}

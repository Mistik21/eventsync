let renewal;
let verifiedInitData;

export function newUuid() {
    if (crypto.randomUUID) return crypto.randomUUID();
    const bytes = crypto.getRandomValues(new Uint8Array(16));
    bytes[6] = (bytes[6] & 15) | 64;
    bytes[8] = (bytes[8] & 63) | 128;
    const hex = Array.from(bytes, byte => byte.toString(16).padStart(2, "0")).join("");
    return [hex.slice(0, 8), hex.slice(8, 12), hex.slice(12, 16), hex.slice(16, 20), hex.slice(20)].join("-");
}

const visitId = newUuid();

async function signInWithTelegram() {
    if (!window.Telegram?.WebApp) await window.loadEventSyncTelegram?.();
    const initData = window.Telegram?.WebApp?.initData;
    if (!initData) {
        return;
    }

    const response = await fetch("/api/auth/telegram", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ initData }),
    });

    if (response.status === 401) {
        return;
    }
    if (!response.ok) {
        throw new Error("Не удалось войти через Telegram.");
    }

    verifiedInitData = initData;
    return initData;
}

function renewSession() {
    renewal ??= signInWithTelegram().finally(() => {
        renewal = undefined;
    });
    return renewal;
}

export async function fetchApi(input, options, initialResponse) {
    const request = new Request(input, options);
    const url = new URL(request.url);
    const localApi = url.origin === window.location.origin && url.pathname.startsWith("/api/");
    if (localApi) request.headers.set("X-EventSync-Visit", visitId);
    const response = (await initialResponse) ?? await fetch(request.clone());

    if (response.status !== 401) {
        return response;
    }

    if (!localApi) {
        return response;
    }

    const initData = verifiedInitData ?? await renewSession();
    if (!initData) {
        return response;
    }

    request.headers.set("X-EventSync-Telegram-Init-Data", initData);
    return fetch(request, { redirect: "error" });
}

export function getSessionErrorMessage() {
    return window.Telegram?.WebApp?.initData
        ? "Не удалось подтвердить вход через Telegram. Попробуйте обновить страницу."
        : "Откройте EventSync кнопкой запуска мини-приложения в боте Telegram.";
}

window.phase10 = {
    showModal(dialog) {
        if (dialog?.isConnected && !dialog.open) dialog.showModal();
    },

    // Gleiche Bedingung wie die Variante "tablet" in Styles/app.css.
    watchTablet(screenInfo) {
        const query = matchMedia('(min-width: 48rem) and (min-device-width: 35rem) and (min-device-height: 35rem)');
        query.addEventListener('change', e => screenInfo.invokeMethodAsync('OnTabletChanged', e.matches));
        return query.matches;
    }
};

// Tablets drehen frei, Handys bleiben im Hochformat. Geht nur in der installierten App, sonst passiert nichts.
if (Math.min(screen.width, screen.height) < 600) {
    screen.orientation?.lock?.('portrait').catch(() => { });
}

// Bittet den Browser, den Spielstand nicht von sich aus aufzuräumen.
navigator.storage?.persist?.();

// Fehlt ohne HTTPS (z. B. beim Testen im WLAN): dann läuft die App, aber nicht offline.
navigator.serviceWorker?.register('service-worker.js', { updateViaCache: 'none' });

// Anzeige-Einstellungen dieses Geräts. Läuft im <head> vor dem ersten Bild, damit nicht kurz die falschen Farben aufblitzen.
window.phase10Display = (() => {
    const isOn = name => localStorage.getItem(`phase10:${name}`) === '1';
    const installed = matchMedia('(display-mode: standalone)').matches || navigator.standalone === true;

    let watcher = null;
    let wakeLock = null;
    let awakeRefused = false;
    let queue = Promise.resolve();

    // Farbe der Statusleiste je Spielart, passend zu base-300 in Styles/app.css.
    const barColors = { phase10: '#0e1f61', skipbo: '#08311a', uno: '#5a0a10', monopolydeal: '#06343a' };

    const notify = () => watcher?.invokeMethodAsync('OnDisplayChanged');

    function applyTheme() {
        const oled = isOn('oled');
        const saved = localStorage.getItem('phase10:spielart')?.toLowerCase();
        const game = saved in barColors ? saved : 'phase10';
        document.documentElement.dataset.theme = oled ? 'phase10-oled' : 'phase10';
        document.documentElement.dataset.game = game;
        document.querySelector('meta[name="theme-color"]').content = oled ? '#000000' : barColors[game];
    }

    // Der Browser hebt die Sperre auf, sobald die App im Hintergrund ist, und verweigert sie z. B. im Energiesparmodus.
    async function syncAwake() {
        const wanted = isOn('awake') && document.visibilityState === 'visible';
        const refusedBefore = awakeRefused;
        awakeRefused = false;
        if (!wanted) {
            await wakeLock?.release();
            wakeLock = null;
        } else if (!wakeLock || wakeLock.released) {
            try {
                wakeLock = await navigator.wakeLock.request('screen');
            } catch {
                wakeLock = null;
                awakeRefused = document.visibilityState === 'visible';
            }
        }
        if (awakeRefused !== refusedBefore) notify();
    }

    // Nacheinander, damit schnelles Umschalten keine zweite Sperre übrig lässt.
    const queueAwake = () => queue = queue.then(syncAwake);

    applyTheme();
    if (navigator.wakeLock) {
        queueAwake();
        document.addEventListener('visibilitychange', queueAwake);
        // Manche Browser erlauben die Sperre erst nach einem Tippen.
        document.addEventListener('click', queueAwake);
    }
    document.addEventListener('fullscreenchange', notify);

    return {
        // Nach einem Wechsel der Spielart.
        applyTheme,

        state: () => ({
            oled: isOn('oled'),
            awake: isOn('awake'),
            awakeRefused,
            fullscreen: document.fullscreenElement !== null,
            canStayAwake: 'wakeLock' in navigator,
            canFullscreen: !installed && document.fullscreenEnabled === true
        }),

        set(name, on) {
            if (on) localStorage.setItem(`phase10:${name}`, '1');
            else localStorage.removeItem(`phase10:${name}`);
            if (name === 'oled') applyTheme();
            else queueAwake();
        },

        // Lässt sich nicht merken: Der Browser erlaubt Vollbild nur direkt nach einem Tippen.
        toggleFullscreen() {
            const change = document.fullscreenElement
                ? document.exitFullscreen()
                : document.documentElement.requestFullscreen({ navigationUI: 'hide' });
            change.catch(notify);
        },

        watch(component) { watcher = component; },
        unwatch() { watcher = null; }
    };
})();

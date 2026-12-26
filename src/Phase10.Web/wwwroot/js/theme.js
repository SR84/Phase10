// Läuft im <head> vor dem ersten Bild, damit die OLED-Variante nicht kurz blau aufblitzt.
window.phase10Theme = {
    isOled: () => localStorage.getItem('phase10:oled') === '1',

    setOled(on) {
        if (on) localStorage.setItem('phase10:oled', '1');
        else localStorage.removeItem('phase10:oled');
        this.apply();
    },

    apply() {
        const oled = this.isOled();
        document.documentElement.dataset.theme = oled ? 'phase10-oled' : 'phase10';
        document.querySelector('meta[name="theme-color"]').content = oled ? '#000000' : '#0e1f61';
    }
};
phase10Theme.apply();

// Theme and colour-blind preferences. Loaded from <head>, so the saved
// preferences are applied before the first paint (no flash of the wrong theme).
(function () {
    function read(key) {
        try {
            return localStorage.getItem(key);
        } catch {
            return null;
        }
    }

    window.c4Theme = {
        // Applies the preferences to the document element and remembers them.
        apply: function (dark, colorBlind) {
            var el = document.documentElement;
            el.dataset.theme = dark ? "dark" : "light";
            el.dataset.cb = colorBlind ? "on" : "off";
            try {
                localStorage.setItem("c4-theme", dark ? "dark" : "light");
                localStorage.setItem("c4-cb", colorBlind ? "1" : "0");
            } catch {
                // Private browsing or storage disabled: the toggle still works for this visit.
            }
        },

        // The saved preferences as a two-element array: theme, colour-blind flag.
        read: function () {
            return [read("c4-theme"), read("c4-cb")];
        },
    };

    window.c4Theme.apply(read("c4-theme") === "dark", read("c4-cb") === "1");
})();
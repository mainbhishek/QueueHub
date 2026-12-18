window.queueHub = {
    requestNotify: async function () {
        if (!("Notification" in window)) return "unsupported";
        if (Notification.permission === "default") {
            return await Notification.requestPermission();
        }
        return Notification.permission;
    },
    notify: function (title, body) {
        if (!("Notification" in window) || Notification.permission !== "granted") return;
        try { new Notification(title, { body: body, silent: false }); } catch { }
    },
    beep: function () {
        try {
            const ctx = new (window.AudioContext || window.webkitAudioContext)();
            const osc = ctx.createOscillator();
            const gain = ctx.createGain();
            osc.type = "sine";
            osc.frequency.value = 880;
            gain.gain.value = 0.05;
            osc.connect(gain);
            gain.connect(ctx.destination);
            osc.start();
            setTimeout(() => { osc.stop(); ctx.close(); }, 280);
        } catch { }
    },
    copyText: async function (text) {
        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                await navigator.clipboard.writeText(text);
                return true;
            }
        } catch { }
        return false;
    },
    saveToken: function (id, tokenNumber) {
        try {
            localStorage.setItem("queuehub.lastToken", JSON.stringify({ id: id, tokenNumber: tokenNumber }));
        } catch { }
    },
    getToken: function () {
        try {
            const raw = localStorage.getItem("queuehub.lastToken");
            return raw ? JSON.parse(raw) : null;
        } catch {
            return null;
        }
    },
    clearToken: function () {
        try { localStorage.removeItem("queuehub.lastToken"); } catch { }
    },
    confirmAction: function (message) {
        return window.confirm(message);
    }
};

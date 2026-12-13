// JavaScript interop functions called by the Blazor admin panel.
// Kept in a file because the Content Security Policy blocks inline script.
window.getCookie = (cname) => {
    var name = cname + "=";
    var decodedCookie = decodeURIComponent(document.cookie);
    var ca = decodedCookie.split(';');
    for (var i = 0; i < ca.length; i++) {
        var c = ca[i];
        while (c.charAt(0) == ' ') {
            c = c.substring(1);
        }
        if (c.indexOf(name) == 0) {
            return c.substring(name.length, c.length);
        }
    }

    return "";
};

window.deleteCookie = (cname) => {
    document.cookie = cname + "=; expires=Thu, 01 Jan 1970 00:00:00 UTC; path=/;";
};

window.routeOutside = (path) => {
    window.location = path;
};

window.hideBodyOverflow = () => {
    document.body.classList.add("body-no-overflow");
};

window.showBodyOverflow = () => {
    document.body.classList.remove("body-no-overflow");
};

// A page restored from the back/forward cache still holds the signed-in state it had
// when the user left it. Reload it so the server decides again who may see the admin panel.
window.addEventListener("pageshow", (event) => {
    if (event.persisted) {
        window.location.reload();
    }
});

// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(() => {
    const shell = document.querySelector("[data-app-shell]");
    const toggle = document.querySelector("[data-sidebar-toggle]");
    const closeButton = document.querySelector("[data-sidebar-close]");

    if (!shell || !toggle) {
        return;
    }

    const setOpen = isOpen => {
        shell.classList.toggle("sidebar-open", isOpen);
        toggle.setAttribute("aria-expanded", String(isOpen));
    };

    toggle.addEventListener("click", () => {
        setOpen(!shell.classList.contains("sidebar-open"));
    });

    closeButton?.addEventListener("click", () => setOpen(false));
    shell.querySelectorAll(".sidebar-link").forEach(link => {
        link.addEventListener("click", () => setOpen(false));
    });

    document.addEventListener("keydown", event => {
        if (event.key === "Escape") {
            setOpen(false);
        }
    });
})();

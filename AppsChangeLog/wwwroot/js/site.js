document.addEventListener("DOMContentLoaded", function () {
    const sidebar = document.getElementById("sidebar");
    const desktop = window.matchMedia("(min-width: 768px)");

    function showDesktopNavigation() {
        if (desktop.matches && sidebar) {
            sidebar.removeAttribute("aria-hidden");
            sidebar.removeAttribute("aria-modal");
            sidebar.removeAttribute("role");
        }
    }

    sidebar?.addEventListener("hidden.bs.offcanvas", showDesktopNavigation);

    // Remove the mobile backdrop and scroll lock when returning to desktop.
    desktop.addEventListener("change", function (event) {
        if (event.matches && sidebar) {
            bootstrap.Offcanvas.getInstance(sidebar)?.hide();
            showDesktopNavigation();
        }
    });

    const summary = document.querySelector(".validation-summary-errors");
    if (summary) {
        summary.setAttribute("role", "alert");
        summary.setAttribute("tabindex", "-1");
        summary.focus();
    }
});

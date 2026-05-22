(() => {
  function onReady(fn) {
    if (document.readyState === "loading") {
      document.addEventListener("DOMContentLoaded", fn, { once: true });
      return;
    }
    fn();
  }

  onReady(() => {
    const passwordToggles = document.querySelectorAll("[data-sf-toggle-password]");
    passwordToggles.forEach((passwordToggle) => {
      passwordToggle.addEventListener("click", () => {
        const input =
          passwordToggle.closest(".sf-password")?.querySelector("input") ??
          document.querySelector('input[type="password"]');
        if (!input) return;

        const nextType = input.type === "password" ? "text" : "password";
        input.type = nextType;

        const label = passwordToggle.querySelector(".sf-password-toggle-text");
        const showText = passwordToggle.getAttribute("data-show-text") ?? "Show";
        const hideText = passwordToggle.getAttribute("data-hide-text") ?? "Hide";
        if (label) label.textContent = nextType === "password" ? showText : hideText;
      });
    });

    const tenantToggle = document.querySelector("[data-sf-toggle-tenant]");
    const tenantSlot = document.querySelector("[data-sf-tenant-slot]");
    if (tenantToggle && tenantSlot) {
      tenantToggle.addEventListener("click", () => {
        tenantSlot.classList.toggle("is-open");
      });
    }
  });
})();

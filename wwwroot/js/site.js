// Theme toggle (light / dark) + mobile nav.
// The initial theme is applied by the inline script in <head> (_Layout) to avoid a flash.
(() => {
  const root = document.documentElement;
  const KEY = 'theme';

  const getStored = () => { try { return localStorage.getItem(KEY); } catch { return null; } };
  const setStored = (v) => { try { localStorage.setItem(KEY, v); } catch { /* storage blocked */ } };

  const applyTheme = (dark) => {
    root.classList.toggle('dark', dark);
    document.dispatchEvent(new CustomEvent('themechange', { detail: { dark } }));
  };

  // Click handlers (event delegation)
  document.addEventListener('click', (e) => {
    const themeBtn = e.target.closest('[data-theme-toggle]');
    if (themeBtn) {
      const dark = !root.classList.contains('dark');
      setStored(dark ? 'dark' : 'light');
      applyTheme(dark);
      return;
    }

    const navBtn = e.target.closest('[data-nav-toggle]');
    if (navBtn) {
      const nav = document.getElementById(navBtn.getAttribute('aria-controls'));
      if (!nav) return;
      const open = nav.dataset.open !== 'true';
      nav.dataset.open = String(open);
      navBtn.setAttribute('aria-expanded', String(open));
    }
  });

  // Follow the OS setting until the user picks a theme manually
  window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', (e) => {
    if (!getStored()) applyTheme(e.matches);
  });
})();

document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-password-toggle]');
    if (!btn) return;
    var input = btn.closest('.password-field').querySelector('input');
    var show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    btn.setAttribute('aria-pressed', show ? 'true' : 'false');
    btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
    btn.querySelector('[data-icon-show]').classList.toggle('hidden', show);
    btn.querySelector('[data-icon-hide]').classList.toggle('hidden', !show);
});

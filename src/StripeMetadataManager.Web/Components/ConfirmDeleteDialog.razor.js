export function activate(root) {
  const selector =
    'button:not([disabled]), [href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';
  const focusable = [...root.querySelectorAll(selector)];

  const first = focusable[0];
  const last = focusable[focusable.length - 1];
  first?.focus();

  const handler = (event) => {
    if (event.key !== 'Tab' || focusable.length === 0) {
      return;
    }

    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last?.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first?.focus();
    }
  };

  root.addEventListener('keydown', handler);

  return {
    dispose() {
      root.removeEventListener('keydown', handler);
    },
  };
}

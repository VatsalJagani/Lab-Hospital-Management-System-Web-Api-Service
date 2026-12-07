// Hospital Portal: the little JavaScript the pages use. Everything works without it.
(function () {
  'use strict';

  // Ask before something that can't be undone.
  document.addEventListener('submit', function (event) {
    var message = event.target.getAttribute('data-confirm');
    if (message && !window.confirm(message)) { event.preventDefault(); }
  });

  // On the shift schedule, picking a name saves it; the Save buttons are only for no-script use.
  document.querySelectorAll('select[data-autosubmit]').forEach(function (select) {
    var button = select.form.querySelector('[data-autosubmit-button]');
    if (button) { button.hidden = true; }
    select.addEventListener('change', function () { select.form.requestSubmit(); });
  });

  document.addEventListener('click', function (event) {
    if (event.target.closest('[data-print]')) { window.print(); }
  });
})();

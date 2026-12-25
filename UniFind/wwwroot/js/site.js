/* UniFind interactivity (plain JavaScript, no extra libraries)
   1. Live search + dynamic filtering with a live result counter
   2. Image preview with client-side type/size checks before upload
   3. Live password-rule checklist on the Register form
   4. Live character counters
   5. Admin "Reject" panel that opens without a page reload
   6. Small helpers: max date = today, double-submit guard, auto-dismiss alerts
   Form validation (required, length, email, compare) comes from the data
   annotations through jQuery Unobtrusive Validation. The server re-checks everything. */
(function () {
    'use strict';

    // ---------- 1. Live search + filters ----------
    const grid = document.getElementById('itemGrid');
    if (grid) {
        const search = document.getElementById('Search');
        const category = document.getElementById('CategoryId');
        const status = document.getElementById('Status');
        const cards = Array.from(grid.querySelectorAll('.item-card'));
        const shown = document.getElementById('shownCount');
        const empty = document.getElementById('emptyState');

        const apply = () => {
            const q = (search ? search.value : '').trim().toLowerCase();
            const c = category ? category.value : '';
            const s = status ? status.value : '';
            let visible = 0;

            cards.forEach(card => {
                const match =
                    (!q || card.dataset.search.includes(q)) &&
                    (!c || card.dataset.category === c) &&
                    (!s || card.dataset.status === s);
                card.hidden = !match;
                if (match) visible++;
            });

            shown.textContent = visible;
            empty.hidden = visible !== 0;
        };

        [search, category, status].forEach(el => {
            if (!el) return;
            el.addEventListener('input', apply);
            el.addEventListener('change', apply);
        });
        apply();
    }

    // ---------- 2. Image preview + validation ----------
    const ALLOWED = ['image/jpeg', 'image/png', 'image/webp'];
    const MAX_BYTES = 5 * 1024 * 1024;

    document.querySelectorAll('[data-image-input]').forEach(input => {
        const preview = document.querySelector(input.dataset.preview);
        const error = input.parentElement.querySelector('.file-error');
        let objectUrl = null;

        const showError = message => { if (error) error.textContent = message; };

        input.addEventListener('change', () => {
            showError('');
            if (objectUrl) { URL.revokeObjectURL(objectUrl); objectUrl = null; }
            const file = input.files[0];

            if (!file) {                      // selection cleared: go back to the saved image (if any)
                const original = preview.dataset.original;
                if (original) { preview.src = original; preview.hidden = false; } else { preview.hidden = true; }
                return;
            }
            if (!ALLOWED.includes(file.type)) {
                showError('Only JPEG, PNG or WebP images are allowed.');
                input.value = ''; return;
            }
            if (file.size > MAX_BYTES) {
                showError('The image must be 5 MB or smaller.');
                input.value = ''; return;
            }
            objectUrl = URL.createObjectURL(file);
            preview.src = objectUrl;
            preview.hidden = false;
        });
    });

    // ---------- 3. Password checklist ----------
    const pw = document.querySelector('[data-password-input]');
    const rules = document.getElementById('pwRules');
    if (pw && rules) {
        const tests = {
            length: v => v.length >= 8,
            digit: v => /\d/.test(v),
            upper: v => /[A-Z]/.test(v)
        };
        pw.addEventListener('input', () => {
            rules.querySelectorAll('li').forEach(li => {
                li.classList.toggle('ok', tests[li.dataset.rule](pw.value));
            });
        });
    }

    // ---------- 4. Character counters ----------
    document.querySelectorAll('textarea[data-counter]').forEach(area => {
        const counter = area.parentElement.querySelector('.char-counter');
        if (!counter) return;
        const max = area.getAttribute('maxlength');
        const update = () => { counter.textContent = area.value.length + ' / ' + max; };
        area.addEventListener('input', update);
        update();
    });

    // ---------- 5. Toggle panels (Reject) ----------
    document.querySelectorAll('[data-toggle-target]').forEach(btn => {
        btn.addEventListener('click', () => {
            const target = document.querySelector(btn.dataset.toggleTarget);
            if (!target) return;
            target.hidden = !target.hidden;
            btn.setAttribute('aria-expanded', String(!target.hidden));
            if (!target.hidden) { const field = target.querySelector('textarea'); if (field) field.focus(); }
        });
    });
    // ---------- 6. Live table filter (Admin accounts page) ----------
    document.querySelectorAll('[data-table-filter]').forEach(input => {
        const rows = document.querySelectorAll(input.dataset.tableFilter + ' tbody tr');
        input.addEventListener('input', () => {
            const q = input.value.trim().toLowerCase();
            rows.forEach(row => { row.hidden = q !== '' && !row.textContent.toLowerCase().includes(q); });
        });
    });
    // ---------- Chat: scroll to the newest message and refresh every 5 seconds ----------
    const chatThread = document.getElementById('chatThread');
    if (chatThread) {
        const scrollDown = () => { chatThread.scrollTop = chatThread.scrollHeight; };
        scrollDown();

        setInterval(async () => {
            if (document.hidden) return;                       // do nothing while the tab is in the background
            try {
                const res = await fetch(location.href);
                if (!res.ok) return;
                const html = await res.text();
                const fresh = new DOMParser().parseFromString(html, 'text/html').getElementById('chatThread');
                if (fresh && fresh.innerHTML !== chatThread.innerHTML) {
                    const atBottom = chatThread.scrollHeight - chatThread.scrollTop - chatThread.clientHeight < 60;
                    chatThread.innerHTML = fresh.innerHTML;
                    if (atBottom) scrollDown();                    // do not yank the view if the user scrolled up
                }
            } catch (e) { /* ignore network errors, try again later */ }
        }, 5000);
    }
    // ---------- 7. Helpers ----------
    const today = new Date();
    const iso = today.getFullYear() + '-' +
        String(today.getMonth() + 1).padStart(2, '0') + '-' +
        String(today.getDate()).padStart(2, '0');
    document.querySelectorAll('input[type="date"][data-max-today]').forEach(i => i.max = iso);

    document.querySelectorAll('form[data-once]').forEach(form => {
        form.addEventListener('submit', () => {
            form.querySelectorAll('button[type="submit"]').forEach(b => { b.disabled = true; });
        });
    });

    document.querySelectorAll('.uf-alert').forEach(alertEl => {
        setTimeout(() => {
            if (window.bootstrap) bootstrap.Alert.getOrCreateInstance(alertEl).close();
        }, 6000);
    });
})();

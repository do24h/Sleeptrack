document.querySelectorAll('input[type="range"]').forEach(input => input.addEventListener('input', () => {
    input.parentElement.querySelector('output').textContent = input.value + '/10';
}));
document.querySelector('[data-table-search]')?.addEventListener('input', event => {
    const query = event.target.value.toLocaleLowerCase('fr');
    document.querySelectorAll('.entries tbody tr').forEach(row => {
        row.hidden = !row.textContent.toLocaleLowerCase('fr').includes(query);
    });
});
document.querySelectorAll('.delete-row').forEach(button => button.addEventListener('click', () => {
    if (confirm('Retirer cette ligne de démonstration ?')) button.closest('tr').remove();
}));
document.querySelector('[data-entry-form]')?.addEventListener('submit', event => {
    event.preventDefault();
    event.currentTarget.querySelector('[role="status"]').textContent =
        'Formulaire validé. Ceci est une démonstration : aucune donnée nʼa été enregistrée.';
});
document.querySelector('.discard')?.addEventListener('click', () => {
    document.querySelector('[data-entry-form]').reset();
    document.querySelectorAll('input[type="range"]').forEach(input => input.dispatchEvent(new Event(
        'input')));
});

function updateClock() {
    const now = new Date();
    const h = document.querySelector('[data-hour]');
    const m = document.querySelector('[data-minute]');
    if (h) h.textContent = String(now.getHours()).padStart(2, '0');
    if (m) m.textContent = String(now.getMinutes()).padStart(2, '0');
}
updateClock();
setInterval(updateClock, 30000);

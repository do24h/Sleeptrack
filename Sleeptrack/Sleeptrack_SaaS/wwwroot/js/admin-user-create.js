(() => {
    const role = document.querySelector("[data-user-role-select]");
    const fields = document.querySelector("[data-administrator-fields]");
    const memberHint = document.querySelector("[data-member-registration-hint]");
    const submit = document.querySelector("#admin-user-create-form button[type='submit']");

    if (!role || !fields || !memberHint || !submit) return;

    const updateRoleFields = () => {
        const isAdministrator = role.value === "Administrator";
        fields.hidden = !isAdministrator;
        memberHint.hidden = isAdministrator;
        fields.querySelectorAll("input").forEach(input => {
            input.disabled = !isAdministrator;
            input.required = isAdministrator;
        });
        submit.textContent = isAdministrator
            ? submit.dataset.administratorLabel
            : submit.dataset.memberLabel;
    };

    role.addEventListener("change", updateRoleFields);
    updateRoleFields();
})();

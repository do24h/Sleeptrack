(() => {
    const root = document.getElementById('react-night-form');
    if (!window.React || !window.ReactDOM) return;

    const settings = root.dataset;
    const labels = JSON.parse(settings.labels);
    const { useEffect, useRef, useState } = React;
    // Les champs Razor partagés fournissent les libellés et les contraintes du formulaire.
    const fields = Array.from(root.querySelectorAll('.form-grid label'), label => {
        const input = label.querySelector('input, textarea');
        return {
            name: input.name,
            type: input.tagName === 'TEXTAREA' ? 'textarea' : input.type,
            initialValue: input.value,
            requiredMessage: input.getAttribute('data-val-required'),
            rangeMessage: input.getAttribute('data-val-range'),
            lengthMessage: input.getAttribute('data-val-length'),
            label: label.firstChild.textContent.trim(),
            constraints: Object.fromEntries(['required', 'min', 'max', 'step', 'maxlength', 'rows']
                .filter(attribute => input.hasAttribute(attribute))
                .map(attribute => [attribute === 'maxlength' ? 'maxLength' : attribute,
                    attribute === 'required' ? true : input.getAttribute(attribute)]))
        };
    });

    function NightForm() {
        const [values, setValues] = useState(() =>
            Object.fromEntries(fields.map(field => [field.name, field.initialValue])));
        const [errors, setErrors] = useState({});
        const [message, setMessage] = useState('');
        const [saving, setSaving] = useState(false);
        const form = useRef(null);
        const pending = useRef(false);
        const showValidation = useRef(false);

        useEffect(() => {
            if (!showValidation.current) return;
            showValidation.current = false;
            const firstInvalid = form.current.querySelector('[aria-invalid="true"]');
            if (!firstInvalid) return;
            form.current.dispatchEvent(new Event('sleeptrack:validation-errors', { bubbles: true }));
            if (!document.getElementById('stPopup')?.open) firstInvalid.focus();
        }, [errors]);

        async function submit(event) {
            event.preventDefault();
            if (pending.current) return;
            const fieldErrors = {};
            for (const { name, type, requiredMessage, rangeMessage, lengthMessage } of fields) {
                const input = form.current.elements.namedItem(name);
                if (!input.validity.valid) {
                    const validity = input.validity;
                    let error = labels['Validation.Summary'];
                    if (validity.valueMissing && requiredMessage) {
                        error = requiredMessage;
                    } else if (type === 'date' && (validity.rangeUnderflow || validity.rangeOverflow)) {
                        error = labels[validity.rangeUnderflow ? 'Validation.DateTooOld' : 'Validation.DateFuture'];
                    } else if (type === 'time') {
                        error = labels['Validation.HabitTime'];
                    } else if ((validity.rangeUnderflow || validity.rangeOverflow) && rangeMessage) {
                        error = rangeMessage;
                    } else if (validity.tooLong && lengthMessage) {
                        error = lengthMessage;
                    }
                    fieldErrors[name] = [error];
                }
            }
            if (Object.keys(fieldErrors).length) {
                setMessage('');
                showValidation.current = true;
                setErrors(fieldErrors);
                return;
            }

            pending.current = true;
            setSaving(true);
            setErrors({});
            setMessage('');

            try {
                const token = await fetch(settings.tokenUrl, { cache: 'no-store' });
                if (!token.ok || token.redirected) throw new Error();
                const { headerName, requestToken } = await token.json();

                const payload = Object.fromEntries(fields.map(({ name, type }) => {
                    const value = values[name];
                    if (value === '') return [name, null];
                    if (type === 'number' || type === 'range') return [name, Number(value)];
                    if (type === 'time') return [name, value + ':00'];
                    return [name, value];
                }));
                const result = await fetch(settings.saveUrl, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', [headerName]: requestToken },
                    body: JSON.stringify(payload)
                });

                if (!result.redirected && result.status === 201) {
                    window.location.assign(settings.listUrl);
                    return;
                }
                if (result.status === 409) {
                    showValidation.current = true;
                    setErrors({ Date: [labels['Nights.DuplicateDate']] });
                } else if (result.status === 400 && result.headers.get('content-type')?.includes('json')) {
                    const problem = await result.json();
                    const mapped = {};
                    for (const [key, messages] of Object.entries(problem.errors || {})) {
                        const name = key.split('.').pop().toLowerCase();
                        const field = fields.find(item => item.name.toLowerCase() === name);
                        if (field) mapped[field.name] = messages;
                    }
                    if (!Object.keys(mapped).length) throw new Error();
                    showValidation.current = true;
                    setErrors(mapped);
                } else {
                    throw new Error();
                }
            } catch {
                setMessage(labels['Nights.React.Failed']);
            }
            pending.current = false;
            setSaving(false);
        }

        return (
            <form ref={form} className="card entry-form" noValidate onSubmit={submit} aria-busy={saving}>
                {message && <p role="alert">{message}</p>}
                <div className="form-grid">
                    {fields.map(({ name, type, label, constraints }) => {
                        const id = 'react-night-' + name;
                        const range = type === 'range';
                        const className = range ? 'wide range-label' : type === 'textarea' ? 'wide' : undefined;
                        const props = {
                            ...constraints, id, name, value: values[name],
                            className: errors[name] ? 'input-validation-error' : undefined,
                            'aria-invalid': Boolean(errors[name]), 'aria-describedby': id + '-error',
                            onChange: event => {
                                const value = event.target.value;
                                setValues(previous => ({ ...previous, [name]: value }));
                                if (event.target.validity.valid) {
                                    setErrors(previous => {
                                        if (!previous[name]) return previous;
                                        const next = { ...previous };
                                        delete next[name];
                                        return next;
                                    });
                                }
                            }
                        };
                        return (
                            <label key={name} htmlFor={id} className={className}>
                                {label}
                                {range && <output htmlFor={id}><bdi dir="ltr">{values[name]}/10</bdi></output>}
                                {type === 'textarea' ? <textarea {...props} /> : <input {...props} type={type} />}
                                <span id={id + '-error'} className="st-error-text" aria-live="polite">
                                    {errors[name]?.join(' ')}
                                </span>
                            </label>
                        );
                    })}
                </div>
                <div className="form-actions">
                    <button className="button" type="submit" disabled={saving}>
                        {labels[saving ? 'Nights.React.Sending' : 'Nights.Save']}
                    </button>
                    <a className="button neutral" href={settings.listUrl}>{labels['Nights.Back']}</a>
                </div>
            </form>
        );
    }

    ReactDOM.createRoot(root).render(<NightForm />);
})();
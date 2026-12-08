export const forms = {
    sleep: {
        title: 'Nouvelle nuit',
        fields: [
            { key: 'date', label: 'Date de la nuit', format: 'AAAA-MM-JJ', type: 'date' },
            { key: 'bedtime', label: 'Coucher', format: 'HH:MM', type: 'time', initial: '23:00' },
            { key: 'wakeTime', label: 'Réveil', format: 'HH:MM', type: 'time', initial: '07:00' },
            { key: 'sleepOnsetMinutes', label: 'Endormissement (min)', min: 0, max: 300, initial: '0' },
            { key: 'awakenings', label: 'Nombre de réveils', min: 0, max: 20, initial: '0' },
            { key: 'qualityRating', label: 'Qualité du sommeil', min: 1, max: 10, initial: '7' },
            { key: 'refreshmentRating', label: 'Repos au réveil', min: 1, max: 10, initial: '7' }
        ]
    },
    habits: {
        title: 'Nouvelle journée',
        fields: [
            { key: 'date', label: 'Date', format: 'AAAA-MM-JJ', type: 'date' },
            { key: 'caffeineLastTime', label: 'Dernière caféine (facultatif)', format: 'HH:MM', type: 'time', optional: true },
            { key: 'alcoholDrinks', label: 'Consommations d’alcool', min: 0, max: 20, initial: '0' },
            { key: 'screenMinutesBeforeBed', label: 'Écran avant le coucher (min)', min: 0, max: 600, initial: '0' },
            { key: 'exerciseMinutes', label: 'Activité physique (min)', min: 0, max: 480, initial: '0' },
            { key: 'stressLevel', label: 'Niveau de stress', min: 1, max: 10, initial: '5' },
            { key: 'napMinutes', label: 'Sieste (min)', min: 0, max: 480, initial: '0' }
        ]
    }
};

export function initialDraft(kind) {
    const date = new Date();
    if (kind === 'sleep') date.setDate(date.getDate() - 1);
    const localDay = [date.getFullYear(), date.getMonth() + 1, date.getDate()]
        .map(value => String(value).padStart(2, '0')).join('-');
    return {
        ...Object.fromEntries(forms[kind].fields.map(field => [field.key, field.initial ?? ''])),
        date: localDay,
        notes: ''
    };
}

export function journalPayload(kind, draft) {
    const payload = { notes: draft.notes.trim() || null };
    for (const field of forms[kind].fields) {
        const value = draft[field.key].trim();
        if (field.type === 'date') {
            const date = new Date(`${value}T00:00:00Z`);
            if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || Number.isNaN(date.getTime()) ||
                date.toISOString().slice(0, 10) !== value) {
                throw new Error('Entre une date valide au format AAAA-MM-JJ.');
            }
            payload[field.key] = value;
        } else if (field.type === 'time') {
            if (!value && field.optional) {
                payload[field.key] = null;
            } else {
                if (!/^(?:[01]\d|2[0-3]):[0-5]\d$/.test(value)) {
                    throw new Error(`${field.label} · Entre une heure au format HH:MM.`);
                }
                payload[field.key] = value + ':00';
            }
        } else {
            const number = Number(value);
            if (!/^\d+$/.test(value) || number < field.min || number > field.max) {
                throw new Error(`${field.label} · Entre un entier de ${field.min} à ${field.max}.`);
            }
            payload[field.key] = number;
        }
    }
    return payload;
}

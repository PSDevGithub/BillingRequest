window.billingRequestForm = {
    focusFirstInvalid: function () {
        window.requestAnimationFrame(function () {
            const field = document.querySelector('.legacy-form .invalid:not([disabled]), .legacy-form [aria-invalid="true"]:not([disabled])');
            if (field) {
                field.focus({ preventScroll: true });
                field.scrollIntoView({ behavior: 'smooth', block: 'center' });
                return;
            }
            const summary = document.querySelector('.legacy-form .validation-errors, .legacy-form .calculation-error');
            if (summary) summary.scrollIntoView({ behavior: 'smooth', block: 'center' });
        });
    }
};

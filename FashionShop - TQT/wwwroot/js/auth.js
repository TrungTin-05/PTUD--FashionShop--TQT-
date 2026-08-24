/**
 * Auth Form JavaScript
 * Handles interactions for login and register forms
 */

document.addEventListener('DOMContentLoaded', function() {
    initializeAuthForm();
});

/**
 * Initialize auth form interactions
 */
function initializeAuthForm() {
    // Handle form submission
    const forms = document.querySelectorAll('form');
    forms.forEach(form => {
        form.addEventListener('submit', function(e) {
            // Optional: Add loading state
            const submitBtn = form.querySelector('button[type="submit"]');
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Đang xử lý...';
            }
        });
    });

    // Close alert on dismiss
    const closeButtons = document.querySelectorAll('.btn-close');
    closeButtons.forEach(btn => {
        btn.addEventListener('click', function() {
            const alert = this.closest('.alert');
            if (alert) {
                alert.style.animation = 'slideOutUp 0.3s ease-out forwards';
                setTimeout(() => {
                    alert.remove();
                }, 300);
            }
        });
    });

    // Prevent whitespace at start of inputs
    const inputs = document.querySelectorAll('input[type="text"], input[type="email"], input[type="tel"]');
    inputs.forEach(input => {
        input.addEventListener('input', function() {
            this.value = this.value.trimStart();
        });
    });
}

/**
 * Toggle password visibility
 * Called from inline onclick in forms
 */
function togglePassword(fieldId) {
    const field = document.getElementById(fieldId);
    const button = event.target.closest('.btn-toggle-password');
    const icon = button.querySelector('i');

    if (!field) return;

    if (field.type === 'password') {
        field.type = 'text';
        icon.classList.remove('fa-eye');
        icon.classList.add('fa-eye-slash');
    } else {
        field.type = 'password';
        icon.classList.remove('fa-eye-slash');
        icon.classList.add('fa-eye');
    }
}

/**
 * Validate email format
 */
function isValidEmail(email) {
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return emailRegex.test(email);
}

/**
 * Validate phone number (10+ digits)
 */
function isValidPhoneNumber(phone) {
    const phoneRegex = /\d/g;
    const digits = phone.match(phoneRegex);
    return digits && digits.length >= 10;
}

/**
 * Format phone number while typing
 */
function formatPhoneNumber(input) {
    let value = input.value.replace(/\D/g, ''); // Remove non-digits

    if (value.length > 10) {
        value = value.slice(0, 10);
    }

    if (value.length >= 3 && value.length < 6) {
        value = value.slice(0, 3) + ' ' + value.slice(3);
    } else if (value.length >= 6) {
        value = value.slice(0, 3) + ' ' + value.slice(3, 6) + ' ' + value.slice(6);
    }

    input.value = value;
}

/**
 * Slide out up animation for alerts
 */
const style = document.createElement('style');
style.textContent = `
    @keyframes slideOutUp {
        from {
            opacity: 1;
            transform: translateY(0);
        }
        to {
            opacity: 0;
            transform: translateY(-20px);
        }
    }
`;
document.head.appendChild(style);

/**
 * Real-time validation feedback
 */
function validateField(field) {
    field.addEventListener('blur', function() {
        const value = this.value.trim();

        if (this.name === 'email' || this.name === 'emailOrPhone') {
            if (value && !isValidEmail(value) && value.includes('@')) {
                this.classList.add('is-invalid');
            } else {
                this.classList.remove('is-invalid');
            }
        }

        if (this.name === 'phoneNumber') {
            if (value && !isValidPhoneNumber(value)) {
                this.classList.add('is-invalid');
            } else {
                this.classList.remove('is-invalid');
            }
        }
    });
}

// Apply validation to all relevant fields
document.addEventListener('DOMContentLoaded', function() {
    const fields = document.querySelectorAll('input[type="email"], input[type="tel"], input[name="emailOrPhone"]');
    fields.forEach(field => validateField(field));

    // Phone number formatting
    const phoneFields = document.querySelectorAll('input[type="tel"], input[name="phoneNumber"]');
    phoneFields.forEach(field => {
        field.addEventListener('input', function() {
            formatPhoneNumber(this);
        });
    });
});

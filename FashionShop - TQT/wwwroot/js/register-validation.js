// Email validation
document.addEventListener('DOMContentLoaded', function() {
    const emailInput = document.getElementById("email");
    if (emailInput) {
        emailInput.addEventListener("invalid", function(event) {
            validateEmail(this);
        });

        emailInput.addEventListener("input", function() {
            this.setCustomValidity("");
        });

        emailInput.addEventListener("blur", function() {
            validateEmail(this);
        });
    }
});

function validateEmail(emailElement) {
    const email = emailElement.value.trim();

    // Check 1: Basic format
    if (!email.includes("@") || !email.includes(".")) {
        emailElement.setCustomValidity("Email phải có @ và domain");
        return false;
    }

    // Check 2: @ position
    const atIndex = email.indexOf("@");
    const lastAtIndex = email.lastIndexOf("@");
    if (atIndex !== lastAtIndex || atIndex === 0) {
        emailElement.setCustomValidity("Email không hợp lệ (chỉ có 1 @)");
        return false;
    }

    // Check 3: Domain part
    const domain = email.substring(atIndex + 1);
    const lastDotIndex = domain.lastIndexOf(".");

    if (lastDotIndex === -1 || lastDotIndex === 0 || lastDotIndex === domain.length - 1) {
        emailElement.setCustomValidity("Domain email không hợp lệ");
        return false;
    }

    // Check 4: TLD (Top Level Domain) - phải ít nhất 2 ký tự
    const tld = domain.substring(lastDotIndex + 1);
    if (tld.length < 2) {
        emailElement.setCustomValidity("TLD phải ít nhất 2 ký tự (ví dụ: .com, .vn)");
        return false;
    }

    // Check 5: Username part
    const username = email.substring(0, atIndex);
    if (username.length < 2) {
        emailElement.setCustomValidity("Username email phải ít nhất 2 ký tự");
        return false;
    }

    // Check 6: No spaces
    if (email.includes(" ")) {
        emailElement.setCustomValidity("Email không được có khoảng trắng");
        return false;
    }

    // Check 7: Valid characters in domain
    const domainRegex = /^[a-zA-Z0-9.-]+$/;
    if (!domainRegex.test(domain)) {
        emailElement.setCustomValidity("Domain chứa ký tự không hợp lệ");
        return false;
    }

    emailElement.setCustomValidity("");
    return true;
}


/**
 * cart.js - AJAX handling cho Shopping Cart
 */

// Lấy CSRF token
function getAntiForgeryToken() {
    // Ưu tiên lấy từ meta tag
    const tokenElement = document.querySelector('meta[name="csrf-token"]');

    if (tokenElement) {
        return tokenElement.getAttribute('content') || '';
    }

    // Fallback: tìm trong form inputs
    const token =
        document.querySelector('input[name="__RequestVerificationToken"]')?.value ||
        document.querySelector('[name=__RequestVerificationToken]')?.value;

    return token || '';
}

// Kiểm tra user đã đăng nhập chưa
function checkUserLoggedIn() {
    return fetch('/Cart/IsUserLoggedIn')
        .then(response => response.json())
        .then(data => data.isLoggedIn)
        .catch(error => {
            console.error('Error:', error);
            return false;
        });
}

// Redirect đến trang đăng nhập
function redirectToLogin() {
    // Chỉ lấy path + query, KHÔNG dùng window.location.href
    // để tránh tạo returnUrl dạng https://localhost:7183/...
    const returnUrl =
        window.location.pathname + window.location.search;

    window.location.href =
        '/Auth/Login?returnUrl=' +
        encodeURIComponent(returnUrl);
}

/**
 * Thêm sản phẩm vào giỏ (AJAX)
 * @param {number} productId - ID sản phẩm
 * @param {number} quantity - Số lượng (mặc định 1)
 */
function addToCartAjax(productId, quantity = 1) {
    fetch('/Cart/AddToCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: new URLSearchParams({
            productId: productId,
            quantity: quantity
        })
    })
        .then(response => {
            // Handle 401 Unauthorized
            if (response.status === 401) {
                showErrorMessage(
                    'Vui lòng đăng nhập để thêm sản phẩm vào giỏ'
                );

                setTimeout(() => {
                    redirectToLogin();
                }, 1500);

                return null;
            }

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            return response.json();
        })
        .then(data => {
            if (!data) return;

            if (data.success) {
                showSuccessMessage(data.message);
                updateCartIcon(data.cartCount);
                closeModalIfOpen();
            } else {
                showErrorMessage(data.message);
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showErrorMessage('Lỗi khi thêm vào giỏ hàng');
        });
}

/**
 * Cập nhật số lượng sản phẩm trong giỏ (AJAX)
 * @param {number} productId - ID sản phẩm
 * @param {number} quantity - Số lượng mới
 */
function updateCartItem(productId, quantity) {
    fetch('/Cart/UpdateCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: new URLSearchParams({
            productId: productId,
            quantity: quantity
        })
    })
        .then(response => {
            if (response.status === 401) {
                showErrorMessage(
                    'Phiên đăng nhập đã hết, vui lòng đăng nhập lại'
                );

                setTimeout(() => {
                    redirectToLogin();
                }, 1500);

                return null;
            }

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            return response.json();
        })
        .then(data => {
            if (!data) return;

            if (data.success) {
                // Cập nhật thành tiền
                const thanhTienElement =
                    document.getElementById(`thanhTien-${productId}`);

                if (thanhTienElement) {
                    thanhTienElement.textContent =
                        data.thanhTien.toLocaleString('vi-VN');
                }

                // Cập nhật tổng giá
                const totalPriceElement =
                    document.getElementById('totalPrice');

                if (totalPriceElement) {
                    totalPriceElement.textContent =
                        data.totalPrice.toLocaleString('vi-VN') + ' VNĐ';
                }

                // Cập nhật icon giỏ
                updateCartIcon(data.cartCount);

                showSuccessMessage('Cập nhật thành công');
            } else {
                showErrorMessage(data.message);
                location.reload();
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showErrorMessage('Lỗi khi cập nhật giỏ hàng');
        });
}

/**
 * Xóa sản phẩm khỏi giỏ (AJAX)
 * @param {number} productId - ID sản phẩm
 */
function removeCartItem(productId) {
    fetch('/Cart/RemoveFromCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: new URLSearchParams({
            productId: productId
        })
    })
        .then(response => {
            if (response.status === 401) {
                showErrorMessage(
                    'Phiên đăng nhập đã hết, vui lòng đăng nhập lại'
                );

                setTimeout(() => {
                    redirectToLogin();
                }, 1500);

                return null;
            }

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            return response.json();
        })
        .then(data => {
            if (!data) return;

            if (data.success) {
                // Xóa row từ table
                const row = document.getElementById(`row-${productId}`);

                if (row) {
                    row.style.animation =
                        'fadeOut 0.3s ease-out forwards';

                    setTimeout(() => {
                        row.remove();

                        // Reload trang nếu giỏ trống
                        if (
                            document.querySelectorAll('tbody tr').length === 0
                        ) {
                            location.reload();
                        } else {
                            // Cập nhật tổng
                            const totalPriceElement =
                                document.getElementById('totalPrice');

                            if (totalPriceElement) {
                                totalPriceElement.textContent =
                                    data.totalPrice.toLocaleString('vi-VN') +
                                    ' VNĐ';
                            }

                            updateCartIcon(data.cartCount);
                        }
                    }, 300);
                }

                showSuccessMessage(data.message);
            } else {
                showErrorMessage(data.message);
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showErrorMessage('Lỗi khi xóa sản phẩm');
        });
}

/**
 * Xóa toàn bộ giỏ hàng (AJAX)
 */
function clearCartFunction() {
    fetch('/Cart/ClearCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getAntiForgeryToken()
        }
    })
        .then(response => {
            if (response.status === 401) {
                showErrorMessage(
                    'Phiên đăng nhập đã hết, vui lòng đăng nhập lại'
                );

                setTimeout(() => {
                    redirectToLogin();
                }, 1500);

                return null;
            }

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            return response.json();
        })
        .then(data => {
            if (!data) return;

            if (data.success) {
                showSuccessMessage(data.message);

                // Reload trang
                location.reload();
            } else {
                showErrorMessage(data.message);
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showErrorMessage('Lỗi khi xóa giỏ hàng');
        });
}

/**
 * Xóa sản phẩm khỏi giỏ (alias cho removeCartItem)
 */
function removeFromCart(productId) {
    removeCartItem(productId);
}

/**
 * Tăng số lượng sản phẩm
 */
function increaseQuantity(productId, maxQuantity) {
    const qtyInput = document.getElementById(`qty-${productId}`);
    if (qtyInput) {
        let currentQty = parseInt(qtyInput.value) || 1;
        if (currentQty < maxQuantity) {
            currentQty++;
            qtyInput.value = currentQty;
            updateQuantity(productId, currentQty, maxQuantity);
        }
    }
}

/**
 * Giảm số lượng sản phẩm
 */
function decreaseQuantity(productId, maxQuantity) {
    const qtyInput = document.getElementById(`qty-${productId}`);
    if (qtyInput) {
        let currentQty = parseInt(qtyInput.value) || 1;
        if (currentQty > 1) {
            currentQty--;
            qtyInput.value = currentQty;
            updateQuantity(productId, currentQty, maxQuantity);
        }
    }
}

/**
 * Cập nhật số lượng sản phẩm
 */
function updateQuantity(productId, quantity, maxQuantity) {
    quantity = parseInt(quantity) || 1;

    // Validate quantity
    if (quantity < 1) quantity = 1;
    if (quantity > maxQuantity) quantity = maxQuantity;

    fetch('/Cart/UpdateCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: new URLSearchParams({
            productId: productId,
            quantity: quantity
        })
    })
        .then(response => {
            if (response.status === 401) {
                showErrorMessage('Phiên đăng nhập đã hết, vui lòng đăng nhập lại');
                setTimeout(() => {
                    redirectToLogin();
                }, 1500);
                return null;
            }

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            return response.json();
        })
        .then(data => {
            if (!data) return;

            if (data.success) {
                // Cập nhật thành tiền
                const thanhTienElement = document.getElementById(`thanhTien-${productId}`);
                if (thanhTienElement) {
                    thanhTienElement.textContent = data.thanhTien.toLocaleString('vi-VN');
                }

                // Cập nhật tổng giá
                const totalPriceElement = document.getElementById('totalPrice');
                if (totalPriceElement) {
                    totalPriceElement.textContent = data.totalPrice.toLocaleString('vi-VN') + ' VND';
                }

                // Cập nhật icon giỏ
                updateCartIcon(data.cartCount);

                showSuccessMessage('Cập nhật thành công');
            } else {
                showErrorMessage(data.message);
                location.reload();
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showErrorMessage('Lỗi khi cập nhật giỏ hàng');
        });
}

/**
 * Cập nhật icon giỏ hàng với số lượng
 * @param {number} count - Số lượng items
 */
function updateCartIcon(count) {
    const cartCountElement =
        document.getElementById('cartCount');

    if (cartCountElement) {
        cartCountElement.textContent = count;

        // Highlight animation
        cartCountElement.style.animation = 'none';

        setTimeout(() => {
            cartCountElement.style.animation =
                'pulse 0.5s ease-in-out';
        }, 10);
    }
}

/**
 * Hiển thị thông báo thành công
 * @param {string} message - Tin nhắn
 */
function showSuccessMessage(message) {
    const alertDiv = document.createElement('div');

    alertDiv.className =
        'alert alert-success alert-dismissible fade show position-fixed';

    alertDiv.style.cssText =
        'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';

    alertDiv.innerHTML = `
        ${message}
        <button type="button"
                class="btn-close"
                data-bs-dismiss="alert"
                aria-label="Close"></button>
    `;

    document.body.appendChild(alertDiv);

    // Tự động ẩn sau 3s
    setTimeout(() => {
        alertDiv.remove();
    }, 3000);
}

/**
 * Hiển thị thông báo lỗi
 * @param {string} message - Tin nhắn lỗi
 */
function showErrorMessage(message) {
    const alertDiv = document.createElement('div');

    alertDiv.className =
        'alert alert-danger alert-dismissible fade show position-fixed';

    alertDiv.style.cssText =
        'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';

    alertDiv.innerHTML = `
        ${message}
        <button type="button"
                class="btn-close"
                data-bs-dismiss="alert"
                aria-label="Close"></button>
    `;

    document.body.appendChild(alertDiv);

    // Tự động ẩn sau 5s
    setTimeout(() => {
        alertDiv.remove();
    }, 5000);
}

/**
 * Đóng modal nếu đang mở
 */
function closeModalIfOpen() {
    const modal =
        document.getElementById('productDetailsModal');

    if (modal) {
        const bsModal =
            bootstrap.Modal.getInstance(modal);

        if (bsModal) {
            bsModal.hide();
        }
    }
}

/**
 * Lấy số lượng items hiện tại trong giỏ
 * (Dùng khi page load để sync icon)
 */
function syncCartCount() {
    fetch('/Cart/GetCartCount')
        .then(response => response.json())
        .then(data => {
            updateCartIcon(data.cartCount);
        })
        .catch(error => {
            console.error('Error:', error);
        });
}

// Gọi sync khi page load
document.addEventListener('DOMContentLoaded', function () {
    syncCartCount();
});

// CSS animation cho fadeOut effect
const style = document.createElement('style');

style.textContent = `
    @keyframes fadeOut {
        from {
            opacity: 1;
            transform: translateX(0);
        }

        to {
            opacity: 0;
            transform: translateX(20px);
        }
    }

    @keyframes pulse {
        0%, 100% {
            transform: scale(1);
        }

        50% {
            transform: scale(1.2);
        }
    }
`;

document.head.appendChild(style);
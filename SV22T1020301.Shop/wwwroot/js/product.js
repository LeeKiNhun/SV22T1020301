// ===== PRODUCT PAGE ONLY - KHÔNG CHẠY Ở TRANG KHÁC =====

// Kiểm tra xem có phải trang product không
if (document.querySelector('.product-page')) {

    // ===== SORTING FUNCTION =====
    window.applySorting = function (sortType) {
        const form = document.getElementById('formSearch');
        if (!form) return;

        const sortByInput = document.getElementById('sortByInput');
        if (sortByInput) {
            sortByInput.value = sortType;
        }

        // Reset về trang 1
        const pageInput = form.querySelector('input[name="Page"]');
        if (pageInput) {
            pageInput.value = 1;
        }

        form.submit();
    };

    // ===== XỬ LÝ MONEY INPUT (CHỈ TRONG PRODUCT PAGE) =====
    document.addEventListener('DOMContentLoaded', function () {
        const productMoneyInputs = document.querySelectorAll('.product-page .money-input');

        productMoneyInputs.forEach(input => {
            // Xóa format khi focus
            input.addEventListener('focus', function () {
                this.value = this.value.replace(/\D/g, '');
            });

            // Format khi blur
            input.addEventListener('blur', function () {
                let value = this.value.replace(/\D/g, '');
                if (value) {
                    this.value = parseInt(value).toLocaleString('vi-VN');
                }
            });

            // Chỉ cho phép nhập số
            input.addEventListener('keypress', function (e) {
                if (e.which < 48 || e.which > 57) {
                    e.preventDefault();
                }
            });
        });

        // Xóa format trước khi submit
        const form = document.getElementById('formSearch');
        if (form) {
            form.addEventListener('submit', function () {
                productMoneyInputs.forEach(input => {
                    input.value = input.value.replace(/\D/g, '');
                });
            });
        }
    });

} // Kết thúc kiểm tra product-page
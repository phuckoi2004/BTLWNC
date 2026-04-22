/**
 * site.js - JavaScript chung cho toàn bộ ứng dụng Đăng ký Học phần
 * Bao gồm: Toast, Confirm AJAX, Tìm kiếm realtime, Loading, CSRF, v.v.
 */

'use strict';

// ================================================================
// 1. TOAST - Thông báo nổi góc phải
// ================================================================
window.hienToast = function (msg, loai = 'success', tuDong = 3500) {
    // Tạo toast element động
    const id = 'toast-' + Date.now();
    const mauNen = {
        success: 'bg-success',
        danger: 'bg-danger',
        warning: 'bg-warning text-dark',
        info: 'bg-info text-dark'
    }[loai] || 'bg-primary';

    const iconMap = {
        success: 'fa-check-circle',
        danger: 'fa-times-circle',
        warning: 'fa-exclamation-triangle',
        info: 'fa-info-circle'
    };

    const container = document.querySelector('.toast-container')
        || (() => {
            const c = document.createElement('div');
            c.className = 'toast-container position-fixed top-0 end-0 p-3';
            c.style.zIndex = 9999;
            document.body.appendChild(c);
            return c;
        })();

    container.insertAdjacentHTML('beforeend', `
        <div id="${id}" class="toast align-items-center text-white border-0 ${mauNen}" role="alert" aria-live="assertive">
            <div class="d-flex">
                <div class="toast-body fw-semibold">
                    <i class="fas ${iconMap[loai] || 'fa-bell'} me-2"></i>${msg}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
            </div>
        </div>`);

    const toastEl = document.getElementById(id);
    const toast = new bootstrap.Toast(toastEl, { delay: tuDong });
    toast.show();
    toastEl.addEventListener('hidden.bs.toast', () => toastEl.remove());
};

// ================================================================
// 2. CONFIRM XÓA - Modal xác nhận xóa bất kỳ
// ================================================================
window.xacNhanXoa = function (url, ten, callback) {
    const existing = document.getElementById('modalXoaChung');
    if (existing) existing.remove();

    document.body.insertAdjacentHTML('beforeend', `
        <div class="modal fade" id="modalXoaChung" tabindex="-1">
            <div class="modal-dialog modal-dialog-centered modal-sm">
                <div class="modal-content" style="border-radius:12px;">
                    <div class="modal-header bg-danger text-white">
                        <h6 class="modal-title"><i class="fas fa-trash me-2"></i>Xác nhận xóa</h6>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        Xóa <strong>${ten}</strong>?<br>
                        <small class="text-danger">Không thể hoàn tác.</small>
                    </div>
                    <div class="modal-footer">
                        <button class="btn btn-sm btn-secondary" data-bs-dismiss="modal">Hủy</button>
                        <button class="btn btn-sm btn-danger" id="btnXoaChung">Xóa</button>
                    </div>
                </div>
            </div>
        </div>`);

    const modal = new bootstrap.Modal(document.getElementById('modalXoaChung'));
    modal.show();

    document.getElementById('btnXoaChung').onclick = async function () {
        modal.hide();
        try {
            const res = await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                body: getAntiForgeryToken()
            });
            const data = await res.json();
            if (data.ok) {
                hienToast('Đã xóa thành công!', 'success');
                if (typeof callback === 'function') callback();
                else setTimeout(() => location.reload(), 800);
            } else {
                hienToast(data.msg || 'Xóa thất bại!', 'danger');
            }
        } catch {
            hienToast('Lỗi kết nối!', 'danger');
        }
    };
};

// ================================================================
// 3. LẤY TOKEN CHỐNG CSRF
// ================================================================
window.getAntiForgeryToken = function () {
    const token = document.querySelector('input[name="__RequestVerificationToken"]');
    return token ? '__RequestVerificationToken=' + encodeURIComponent(token.value) : '';
};

// ================================================================
// 4. TÌM KIẾM REALTIME TRONG BẢNG (lọc phía client)
// ================================================================
window.timKiemBang = function (inputId, tableId) {
    const input = document.getElementById(inputId);
    if (!input) return;

    input.addEventListener('input', function () {
        const tu = this.value.toLowerCase().trim();
        const rows = document.querySelectorAll('#' + tableId + ' tbody tr');
        let dem = 0;
        rows.forEach(row => {
            const van = row.textContent.toLowerCase();
            const an = tu !== '' && !van.includes(tu);
            row.style.display = an ? 'none' : '';
            if (!an) dem++;
        });
        // Hiển thị số kết quả nếu có span#soKetQua
        const soEl = document.getElementById('soKetQua');
        if (soEl) soEl.textContent = dem;
    });
};

// ================================================================
// 5. LOADING OVERLAY
// ================================================================
window.hienLoading = function () {
    let overlay = document.getElementById('loadingOverlay');
    if (!overlay) {
        document.body.insertAdjacentHTML('beforeend', `
            <div id="loadingOverlay" style="position:fixed;inset:0;background:rgba(255,255,255,.7);z-index:9999;display:flex;align-items:center;justify-content:center;">
                <div class="text-center">
                    <div class="spinner-border text-primary mb-2" style="width:3rem;height:3rem;"></div>
                    <div class="fw-semibold text-primary">Đang xử lý...</div>
                </div>
            </div>`);
    } else {
        overlay.style.display = 'flex';
    }
};

window.anLoading = function () {
    const overlay = document.getElementById('loadingOverlay');
    if (overlay) overlay.style.display = 'none';
};

// ================================================================
// 6. AUTO DISMISS ALERT sau 5 giây
// ================================================================
document.addEventListener('DOMContentLoaded', function () {
    // Tự đóng alert thành công sau 5s
    document.querySelectorAll('.alert-success, .alert-info').forEach(function (el) {
        setTimeout(() => {
            const bsAlert = bootstrap.Alert.getOrCreateInstance(el);
            bsAlert?.close();
        }, 5000);
    });

    // Tooltip Bootstrap
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        bootstrap.Tooltip.getOrCreateInstance(el);
    });

    // Tìm kiếm realtime mặc định nếu có #inputTimKiem và #bangDuLieu
    if (document.getElementById('inputTimKiem') && document.getElementById('bangDuLieu')) {
        timKiemBang('inputTimKiem', 'bangDuLieu');
    }
});

// ================================================================
// 7. CONFIRM FORM SUBMIT (dùng cho form xóa thông thường)
// ================================================================
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (!confirm(form.dataset.confirm)) {
                e.preventDefault();
            }
        });
    });
});

// ================================================================
// 8. FORMAT SỐ TIỀN / TÍN CHỈ
// ================================================================
window.formatSo = function (n) {
    return new Intl.NumberFormat('vi-VN').format(n);
};

// ================================================================
// 9. ĐỂ INPUT CAPTCHA TỰ UPPERCASE
// ================================================================
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('input[name="Captcha"]').forEach(function (el) {
        el.addEventListener('input', function () {
            const pos = this.selectionStart;
            this.value = this.value.toUpperCase();
            this.setSelectionRange(pos, pos);
        });
    });
});

// ================================================================
// 10. XÁC NHẬN TRƯỚC KHI RỜI TRANG (tránh mất dữ liệu form)
// ================================================================
window.enableBeforeUnload = function () {
    let dirty = false;
    document.querySelectorAll('form input, form select, form textarea').forEach(el => {
        el.addEventListener('change', () => { dirty = true; });
    });
    document.querySelectorAll('form').forEach(form => {
        form.addEventListener('submit', () => { dirty = false; });
    });
    window.addEventListener('beforeunload', function (e) {
        if (dirty) {
            e.preventDefault();
            e.returnValue = '';
        }
    });
};

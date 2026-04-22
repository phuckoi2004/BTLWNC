// ViewModels/AuthViewModels.cs
using System.ComponentModel.DataAnnotations;

namespace BTLWNC.ViewModels
{
    // ===== ViewModel đăng nhập =====
    public class DangNhapViewModel
    {
        /// <summary>
        /// "SinhVien" hoặc "Admin" — người dùng chọn trước khi nhập mã
        /// </summary>
        [Required(ErrorMessage = "Vui lòng chọn loại tài khoản")]
        [Display(Name = "Đăng nhập với tư cách")]
        public string LoaiTaiKhoan { get; set; } = "SinhVien";

        /// <summary>
        /// Mã đăng nhập: nếu SinhVien = MaSV, nếu Admin = MaAdmin
        /// </summary>
        [Required(ErrorMessage = "Vui lòng nhập mã đăng nhập")]
        [Display(Name = "Mã đăng nhập")]
        public string MaDangNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool GhiNho { get; set; }
    }

    // ===== ViewModel đăng ký tài khoản sinh viên =====
    public class DangKyTaiKhoanViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [MaxLength(100)]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã sinh viên")]
        [MaxLength(20)]
        [Display(Name = "Mã sinh viên")]
        public string MaSV { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email sinh viên")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lớp hành chính")]
        [Display(Name = "Lớp hành chính")]
        public string LopHanhChinh { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn khoa")]
        [Display(Name = "Khoa")]
        public int KhoaId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [DataType(DataType.Password)]
        [Compare("MatKhau", ErrorMessage = "Mật khẩu nhập lại không khớp")]
        [Display(Name = "Nhập lại mật khẩu")]
        public string NhapLaiMatKhau { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã captcha")]
        [Display(Name = "Mã captcha")]
        public string Captcha { get; set; }
    }

    // ===== ViewModel quên mật khẩu =====
    public class QuenMatKhauViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn loại tài khoản")]
        [Display(Name = "Loại tài khoản")]
        public string LoaiTaiKhoan { get; set; } = "SinhVien";

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; }

        /// <summary>
        /// Mã đăng nhập: MaSV hoặc MaAdmin tuỳ loại tài khoản
        /// </summary>
        [Required(ErrorMessage = "Vui lòng nhập mã đăng nhập")]
        [Display(Name = "Mã đăng nhập")]
        public string MaDangNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới")]
        [DataType(DataType.Password)]
        [Compare("MatKhauMoi", ErrorMessage = "Mật khẩu nhập lại không khớp")]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string NhapLaiMatKhauMoi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã captcha")]
        [Display(Name = "Mã captcha")]
        public string Captcha { get; set; }
    }

    // ===== ViewModel sửa thông tin cá nhân =====
    public class SuaThongTinViewModel
    {
        public string Id { get; set; }

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }

        [Display(Name = "Mật khẩu hiện tại")]
        [DataType(DataType.Password)]
        public string MatKhauHienTai { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; }

        [DataType(DataType.Password)]
        [Compare("MatKhauMoi")]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string NhapLaiMatKhauMoi { get; set; }
    }
}
// Models/Users.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    public class Users
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Mã sinh viên — chỉ có khi Role = "SinhVien", null khi là Admin
        /// </summary>
        [MaxLength(20)]
        [Display(Name = "Mã sinh viên")]
        public string? MaSV { get; set; }

        /// <summary>
        /// Mã quản trị viên — chỉ có khi Role = "Admin", null khi là SinhVien
        /// </summary>
        [MaxLength(20)]
        [Display(Name = "Mã quản trị viên")]
        public string? MaAdmin { get; set; }

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [MaxLength(100)]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [MaxLength(100)]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [MaxLength(20)]
        [Display(Name = "Số điện thoại")]
        public string? SoDienThoai { get; set; }

        [MaxLength(100)]
        [Display(Name = "Lớp hành chính")]
        public string? LopHanhChinh { get; set; }

        public int? KhoaId { get; set; }

        [ForeignKey("KhoaId")]
        public Khoa? Khoa { get; set; }

        [Required]
        [Display(Name = "Vai trò")]
        public string Role { get; set; } = "SinhVien"; // "SinhVien" hoặc "Admin"

        public string? PasswordHash { get; set; }

        [Display(Name = "Tổng tín chỉ hiện tại")]
        public int TongTinChiHienTai { get; set; } = 0;

        [Display(Name = "Số lần truy cập")]
        public int SoLanTruyCap { get; set; } = 0;

        [Display(Name = "Ngày tạo")]
        public DateTime NgayTao { get; set; } = DateTime.UtcNow;

        [Display(Name = "Lần truy cập cuối")]
        public DateTime? LanTruyCapCuoi { get; set; }

        // Navigation properties
        public ICollection<DangKy> DangKys { get; set; } = new List<DangKy>();
        public ICollection<KetQuaHocTap> KetQuaHocTaps { get; set; } = new List<KetQuaHocTap>();
        public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
    }
}
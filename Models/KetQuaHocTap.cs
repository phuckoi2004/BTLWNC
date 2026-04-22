using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Kết quả học tập của sinh viên
    /// </summary>
    public class KetQuaHocTap
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn sinh viên")]
        [Display(Name = "Sinh viên")]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public Users SinhVien { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn học phần")]
        [Display(Name = "Học phần")]
        public int HocPhanId { get; set; }

        [ForeignKey("HocPhanId")]
        public HocPhan HocPhan { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn học kỳ")]
        [Display(Name = "Học kỳ")]
        public int HocKyId { get; set; }

        [ForeignKey("HocKyId")]
        public HocKy HocKy { get; set; }

        // Các trường này được tự động điền từ HocPhan trong controller, không cần [Required]
        [MaxLength(20)]
        [Display(Name = "Mã học phần")]
        public string MaHocPhan { get; set; }

        [MaxLength(200)]
        [Display(Name = "Tên học phần")]
        public string TenHocPhan { get; set; }

        [Display(Name = "Số tín chỉ")]
        public int SoTinChi { get; set; }

        [Column(TypeName = "decimal(4,2)")]
        [Display(Name = "Điểm hệ 10")]
        public decimal? DiemThang10 { get; set; }

        [Column(TypeName = "decimal(4,2)")]
        [Display(Name = "Điểm hệ 4")]
        public decimal? DiemThang4 { get; set; }

        [MaxLength(5)]
        [Display(Name = "Điểm chữ")]
        public string DiemChu { get; set; } // A, B+, C, F, P...

        [Display(Name = "Đã qua môn")]
        public bool DaQuaMon { get; set; } = false;

        [Display(Name = "Ngày cập nhật")]
        public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        [Display(Name = "Ghi chú")]
        public string GhiChu { get; set; }
    }
}

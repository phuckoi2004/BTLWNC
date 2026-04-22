using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Đăng ký học phần của sinh viên
    /// </summary>
    public class DangKy
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Sinh viên")]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public Users SinhVien { get; set; }

        [Required]
        [Display(Name = "Lớp học")]
        public int LopHocId { get; set; }

        [ForeignKey("LopHocId")]
        public LopHoc LopHoc { get; set; }

        [Display(Name = "Thời gian đăng ký")]
        public DateTime ThoiGianDangKy { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(30)]
        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = "Đã đăng ký";
        // Các trạng thái: "Đã đăng ký", "Đã hủy", "Chờ xử lý", "Từ chối"

        [Display(Name = "Thời gian hủy")]
        public DateTime? ThoiGianHuy { get; set; }
    }
}

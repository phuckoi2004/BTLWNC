using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Giảng viên
    /// </summary>
    public class GiangVien
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã giảng viên không được để trống")]
        [MaxLength(20)]
        [Display(Name = "Mã giảng viên")]
        public string MaGV { get; set; }

        [Required(ErrorMessage = "Tên giảng viên không được để trống")]
        [MaxLength(100)]
        [Display(Name = "Tên giảng viên")]
        public string TenGV { get; set; }

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [MaxLength(100)]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [Display(Name = "Khoa")]
        public int KhoaId { get; set; }

        [ForeignKey("KhoaId")]
        public Khoa Khoa { get; set; }

        // Navigation properties
        public ICollection<LopHoc> LopHocs { get; set; } = new List<LopHoc>();
    }
}

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Khoa trong trường
    /// </summary>
    public class Khoa
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã khoa không được để trống")]
        [MaxLength(20)]
        [Display(Name = "Mã khoa")]
        public string MaKhoa { get; set; }

        [Required(ErrorMessage = "Tên khoa không được để trống")]
        [MaxLength(100)]
        [Display(Name = "Tên khoa")]
        public string TenKhoa { get; set; }

        [MaxLength(500)]
        [Display(Name = "Mô tả")]
        public string MoTa { get; set; }

        // Navigation properties
        public ICollection<GiangVien> GiangViens { get; set; } = new List<GiangVien>();
        public ICollection<HocPhan> HocPhans { get; set; } = new List<HocPhan>();
        public ICollection<Users> SinhViens { get; set; } = new List<Users>();
    }
}

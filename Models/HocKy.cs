using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Học kỳ
    /// </summary>
    public class HocKy
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã học kỳ không được để trống")]
        [MaxLength(20)]
        [Display(Name = "Mã học kỳ")]
        public string MaHocKy { get; set; } // VD: HK20251, HK20252

        [Required(ErrorMessage = "Tên học kỳ không được để trống")]
        [MaxLength(100)]
        [Display(Name = "Tên học kỳ")]
        public string TenHocKy { get; set; }

        [Required]
        [Display(Name = "Ngày bắt đầu")]
        [DataType(DataType.Date)]
        public DateTime NgayBatDau { get; set; }

        [Required]
        [Display(Name = "Ngày kết thúc")]
        [DataType(DataType.Date)]
        public DateTime NgayKetThuc { get; set; }

        [Display(Name = "Số tín chỉ tối thiểu")]
        [Range(0, 30)]
        public int SoTinChiToiThieu { get; set; } = 0;

        [Display(Name = "Số tín chỉ tối đa")]
        [Range(1, 30)]
        public int SoTinChiToiDa { get; set; } = 25;

        [Display(Name = "Đang hoạt động")]
        public bool DangHoatDong { get; set; } = false;

        // Navigation properties
        public ICollection<HocPhan> HocPhans { get; set; } = new List<HocPhan>();
        public ICollection<KetQuaHocTap> KetQuaHocTaps { get; set; } = new List<KetQuaHocTap>();
    }
}

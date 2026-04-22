using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Học phần (môn học)
    /// </summary>
    public class HocPhan
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã học phần không được để trống")]
        [MaxLength(20)]
        [Display(Name = "Mã học phần")]
        public string MaHP { get; set; }

        [Required(ErrorMessage = "Tên học phần không được để trống")]
        [MaxLength(200)]
        [Display(Name = "Tên học phần")]
        public string TenHP { get; set; }

        [Required(ErrorMessage = "Số tín chỉ không được để trống")]
        [Range(1, 10, ErrorMessage = "Số tín chỉ phải từ 1 đến 10")]
        [Display(Name = "Số tín chỉ")]
        public int SoTinChi { get; set; }

        [Display(Name = "Học kỳ")]
        public int? HocKyId { get; set; }

        [ForeignKey("HocKyId")]
        public HocKy HocKy { get; set; }

        [Required]
        [Display(Name = "Khoa")]
        public int KhoaId { get; set; }

        [ForeignKey("KhoaId")]
        public Khoa Khoa { get; set; }

        // Navigation properties
        public ICollection<LopHoc> LopHocs { get; set; } = new List<LopHoc>();
        public ICollection<HocPhanTienQuyet> HocPhanTienQuyets { get; set; } = new List<HocPhanTienQuyet>();
        public ICollection<KetQuaHocTap> KetQuaHocTaps { get; set; } = new List<KetQuaHocTap>();
    }
}
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Lớp học (một lớp cụ thể của một học phần)
    /// </summary>
    public class LopHoc
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã lớp không được để trống")]
        [MaxLength(30)]
        [Display(Name = "Mã lớp")]
        public string MaLop { get; set; } // VD: IT001.1, CNPM2025.01

        [Required(ErrorMessage = "Tên lớp không được để trống")]
        [MaxLength(100)]
        [Display(Name = "Tên lớp")]
        public string TenLop { get; set; }

        [Required(ErrorMessage = "Hình thức không được để trống")]
        [Display(Name = "Hình thức")]
        public string HinhThuc { get; set; } // Lý thuyết, Thực hành, Online

        [Display(Name = "Số SV tối thiểu")]
        public int SoSVMin { get; set; } = 10;

        [Display(Name = "Số SV tối đa")]
        public int SoSVMax { get; set; } = 80;

        [Display(Name = "Số SV hiện tại")]
        public int SoSVHienTai { get; set; } = 0;

        [Required]
        [Display(Name = "Giảng viên")]
        public int GiangVienId { get; set; }

        [ForeignKey("GiangVienId")]
        public GiangVien GiangVien { get; set; }

        [Required]
        [Display(Name = "Học phần")]
        public int HocPhanId { get; set; }

        [ForeignKey("HocPhanId")]
        public HocPhan HocPhan { get; set; }

        // Computed property - số chỗ còn trống
        [NotMapped]
        public int SoChoConTrong => SoSVMax - SoSVHienTai;

        [NotMapped]
        public bool ConChoTrong => SoSVHienTai < SoSVMax;

        // Navigation properties
        public ICollection<LichHoc> LichHocs { get; set; } = new List<LichHoc>();
        public ICollection<DangKy> DangKys { get; set; } = new List<DangKy>();
    }
}

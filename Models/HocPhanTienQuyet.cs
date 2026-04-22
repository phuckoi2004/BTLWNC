using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho mối quan hệ môn tiên quyết
    /// </summary>
    public class HocPhanTienQuyet
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Học phần hiện tại")]
        public int HocPhanId { get; set; } // Môn hiện tại (VD: Hệ quản trị CSDL)

        [ForeignKey("HocPhanId")]
        public HocPhan HocPhan { get; set; }

        [Required]
        [Display(Name = "Học phần tiên quyết")]
        public int HocPhanTienQuyetId { get; set; } // Môn yêu cầu phải học trước (VD: Quản trị CSDL)

        [ForeignKey("HocPhanTienQuyetId")]
        public HocPhan MonTienQuyet { get; set; }

        [Required]
        [Display(Name = "Bắt buộc")]
        public bool IsBatBuoc { get; set; } = true; // true = Bắt buộc, false = Khuyến nghị

       
    }
}

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTLWNC.Models
{
    /// <summary>
    /// Model đại diện cho Lịch học của một lớp
    /// </summary>
    public class LichHoc
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Lớp học")]
        public int LopHocId { get; set; }

        [ForeignKey("LopHocId")]
        public LopHoc LopHoc { get; set; }

        [Required(ErrorMessage = "Thứ không được để trống")]
        [MaxLength(20)]
        [Display(Name = "Thứ")]
        public string Thu { get; set; } // Thứ 2, Thứ 3, ...

        [Required(ErrorMessage = "Tiết không được để trống")]
        [Display(Name = "Tiết")]
        public string Tiet { get; set; } // Tiết 1-3, 4-6

        [Required(ErrorMessage = "Ca không được để trống")]
        [MaxLength(20)]
        [Display(Name = "Ca học")]
        public string Ca { get; set; } // Sáng, Chiều, Tối

        [Required(ErrorMessage = "Phòng không được để trống")]
        [MaxLength(50)]
        [Display(Name = "Phòng học")]
        public string Phong { get; set; }

        [Display(Name = "Tuần")]
        public int Tuan { get; set; } = 0; // 0 = cả kỳ

        [MaxLength(50)]
        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = "Bình thường"; // Bình thường, Nghỉ, Học bù

        [Display(Name = "Ngày học bù")]
        [DataType(DataType.Date)]
        public DateTime? NgayHocBu { get; set; }
    }
}

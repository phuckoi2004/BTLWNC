using BTLWNC.Models;
using System;
using System.Collections.Generic;

namespace BTLWNC.ViewModels
{
    // ===== ViewModel hiển thị danh sách học phần để đăng ký =====
    public class DanhSachHocPhanViewModel
    {
        public int LopHocId { get; set; }
        public string MaLop { get; set; }
        public string TenLop { get; set; }
        public string TenHocPhan { get; set; }
        public string MaHocPhan { get; set; }
        public int SoTinChi { get; set; }
        public string TenGiangVien { get; set; }
        public string HinhThuc { get; set; }
        public int SoSVHienTai { get; set; }
        public int SoSVMax { get; set; }
        public int SoChoConTrong => SoSVMax - SoSVHienTai;
        public bool ConChoTrong => SoChoConTrong > 0;
        public List<LichHocViewModel> LichHocs { get; set; } = new();
        public bool DaDangKy { get; set; } = false; // SV đã đăng ký lớp này chưa

        // DANH SÁCH TIÊN QUYẾT (để hiển thị trên trang đăng ký)
        public List<TienQuyetViewModel> TienQuyets { get; set; } = new();
    }

    // ===== ViewModel hiển thị lịch học =====
    public class LichHocViewModel
    {
        public string Thu { get; set; }
        public string Tiet { get; set; }
        public string Ca { get; set; }
        public string Phong { get; set; }
        public string TrangThai { get; set; }
    }

    // ===== ViewModel tiên quyết =====
    public class TienQuyetViewModel
    {
        public int HocPhanTienQuyetId { get; set; } // id của học phần tiên quyết
        public string TenHocPhan { get; set; }
        public bool IsBatBuoc { get; set; }
        public bool DaQua { get; set; } // SV đã qua môn này chưa
    }

    // ===== ViewModel kết quả đăng ký =====
    public class KetQuaDangKyViewModel
    {
        public bool ThanhCong { get; set; }
        public string ThongBao { get; set; }
        public List<string> LyDoThatBai { get; set; } = new();
        public DanhSachHocPhanViewModel LopVuaDangKy { get; set; }
    }

    // ===== ViewModel danh sách học phần đã đăng ký =====
    public class HocPhanDaDangKyViewModel
    {
        public int DangKyId { get; set; }
        public int LopHocId { get; set; }
        public string MaLop { get; set; }
        public string TenLop { get; set; }
        public string MaHocPhan { get; set; }
        public string TenHocPhan { get; set; }
        public int SoTinChi { get; set; }
        public string TenGiangVien { get; set; }
        public string TrangThai { get; set; }
        public DateTime ThoiGianDangKy { get; set; }
        public List<LichHocViewModel> LichHocs { get; set; } = new();

        // New: whether there already exists a KetQuaHocTap for this HocPhan (=> cannot cancel)
        public bool CoKetQua { get; set; } = false;
    }

    // ===== ViewModel lịch học theo tuần =====
    public class LichHocTuanViewModel
    {
        public string Thu { get; set; }
        public int ThuSo { get; set; } // 2-8 (CN)
        public string Tiet { get; set; }
        public string Ca { get; set; }
        public string Phong { get; set; }
        public string TenHocPhan { get; set; }
        public string MaLop { get; set; }
        public string TenGiangVien { get; set; }
        public string TrangThai { get; set; }
        public DateTime? NgayHocBu { get; set; }
    }
}

using BTLWNC.Data;
using BTLWNC.Helpers;
using BTLWNC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BTLWNC.Controllers
{
    /// <summary>
    /// Controller dành cho Sinh viên: trang chủ, đăng ký học phần, hủy, xem lịch
    /// </summary>
    public class SinhVienController : Controller
    {
        private readonly AppDbContext _db;

        public SinhVienController(AppDbContext db)
        {
            _db = db;
        }

        // ── Kiểm tra authentication sinh viên ──
        private bool KiemTraDangNhap()
        {
            return User.Identity?.IsAuthenticated == true
                   && User.IsInRole("SinhVien");
        }

        private string LayUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // ====================================================
        // GET: /SinhVien/TrangChu
        // ====================================================
        public async Task<IActionResult> TrangChu()
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");

            var userId = LayUserId();
            var sinhVien = await _db.Users.Include(u => u.Khoa).FirstOrDefaultAsync(u => u.Id == userId);

            ViewBag.SoHocPhanDaDangKy = await _db.DangKys.CountAsync(d => d.UserId == userId && d.TrangThai == "Đã đăng ký");
            ViewBag.TongTinChi = sinhVien?.TongTinChiHienTai ?? 0;

            var hocKy = await _db.HocKys.FirstOrDefaultAsync(h => h.DangHoatDong);
            ViewBag.HocKyHienTai = hocKy?.TenHocKy ?? "Chưa có học kỳ";
            ViewBag.SoTinChiToiDa = hocKy?.SoTinChiToiDa ?? 25;

            return View(sinhVien);
        }


        // ====================================================
        // GET: /SinhVien/DanhSachHocPhan?tuKhoa=&khoaId=
        // ====================================================
        public async Task<IActionResult> DanhSachHocPhan(string tuKhoa, int? khoaId, int? hocKyId)
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");
            var userId = LayUserId();

            var query = _db.LopHocs
                .Include(l => l.HocPhan).ThenInclude(h => h.Khoa)
                .Include(l => l.HocPhan).ThenInclude(h => h.HocKy)
                .Include(l => l.GiangVien)
                .Include(l => l.LichHocs)
                .Include(l => l.DangKys)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(l =>
                    l.HocPhan.TenHP.Contains(tuKhoa) ||
                    l.HocPhan.MaHP.Contains(tuKhoa) ||
                    l.MaLop.Contains(tuKhoa));

            if (khoaId.HasValue)
                query = query.Where(l => l.HocPhan.KhoaId == khoaId);

            if (hocKyId.HasValue)
                query = query.Where(l => l.HocPhan.HocKyId == hocKyId);

            var danhSachLop = await query.ToListAsync();

            var daDangKy = await _db.DangKys
                .Where(d => d.UserId == userId && d.TrangThai == "Đã đăng ký")
                .Select(d => d.LopHocId)
                .ToListAsync();

            // Fetch prereqs for all displayed HocPhan and student's passed courses
            var hocPhanIds = danhSachLop.Select(l => l.HocPhanId).Distinct().ToList();
            var allTienQuyets = await _db.HocPhanTienQuyets
                .Where(h => hocPhanIds.Contains(h.HocPhanId))
                .Include(h => h.MonTienQuyet)
                .ToListAsync();

            var passedHocPhanIds = await _db.KetQuaHocTaps
                .Where(k => k.UserId == userId && k.DaQuaMon)
                .Select(k => k.HocPhanId)
                .ToListAsync();

            var ketQua = danhSachLop.Select(l => new DanhSachHocPhanViewModel
            {
                LopHocId = l.Id,
                MaLop = l.MaLop,
                TenLop = l.TenLop,
                TenHocPhan = l.HocPhan.TenHP,
                MaHocPhan = l.HocPhan.MaHP,
                SoTinChi = l.HocPhan.SoTinChi,
                TenGiangVien = l.GiangVien?.TenGV ?? "N/A",
                HinhThuc = l.HinhThuc,
                SoSVHienTai = l.SoSVHienTai,
                SoSVMax = l.SoSVMax,
                DaDangKy = daDangKy.Contains(l.Id),
                LichHocs = l.LichHocs.Select(lh => new LichHocViewModel
                {
                    Thu = lh.Thu,
                    Tiet = lh.Tiet,
                    Ca = lh.Ca,
                    Phong = lh.Phong,
                    TrangThai = lh.TrangThai
                }).ToList(),
                TienQuyets = allTienQuyets
                    .Where(tq => tq.HocPhanId == l.HocPhanId)
                    .Select(tq =>
                    {
                        var monId = tq.MonTienQuyet?.Id ?? 0;
                        return new TienQuyetViewModel
                        {
                            HocPhanTienQuyetId = tq.HocPhanTienQuyetId,
                            TenHocPhan = tq.MonTienQuyet?.TenHP ?? $"(ID {tq.HocPhanTienQuyetId})",
                            IsBatBuoc = tq.IsBatBuoc,
                            DaQua = monId != 0 && passedHocPhanIds.Contains(monId)
                        };
                    }).ToList()
            }).ToList();

            // Cookie last visit for this page (student)
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachHocPhan");
            SetLastVisitCookie("DanhSachHocPhan");

            ViewBag.DanhSachKhoa = await _db.Khoas.ToListAsync();
            ViewBag.DanhSachHocKy = await _db.HocKys.ToListAsync();
            ViewBag.TuKhoa = tuKhoa;
            return View(ketQua);
        }


        // ====================================================
        // POST: /SinhVien/DangKyLop  (Ajax)
        // ====================================================

        public class DangKyLopRequest
        {
            public int LopHocId { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> DangKyLop([FromBody] DangKyLopRequest request)
        {
            try
            {
                if (!KiemTraDangNhap())
                    return Json(new { thanhCong = false, thongBao = "Phiên đăng nhập hết hạn" });

                if (request == null)
                    return Json(new { thanhCong = false, thongBao = "Dữ liệu gửi lên không hợp lệ" });

                var lopHocId = request.LopHocId;
                var userId = LayUserId();
                var lyDo = new List<string>();

                var lopHoc = await _db.LopHocs
                    .Include(l => l.HocPhan)
                    .Include(l => l.LichHocs)
                    .Include(l => l.DangKys)
                    .FirstOrDefaultAsync(l => l.Id == lopHocId);

                if (lopHoc == null)
                    return Json(new { thanhCong = false, thongBao = "Lớp học không tồn tại" });

                var daDangKy = await _db.DangKys.AnyAsync(d =>
                    d.UserId == userId && d.LopHocId == lopHocId && d.TrangThai == "Đã đăng ký");
                if (daDangKy)
                    return Json(new { thanhCong = false, thongBao = "Bạn đã đăng ký lớp này rồi" });

                if (lopHoc.SoSVHienTai >= lopHoc.SoSVMax)
                    lyDo.Add("Lớp học đã đầy");

                var sinhVien = await _db.Users.FindAsync(userId);
                if (sinhVien == null)
                    return Json(new { thanhCong = false, thongBao = "Không tìm thấy thông tin sinh viên" });

                var hocKy = await _db.HocKys.FirstOrDefaultAsync(h => h.DangHoatDong);
                if (hocKy != null && sinhVien.TongTinChiHienTai + lopHoc.HocPhan.SoTinChi > hocKy.SoTinChiToiDa)
                    lyDo.Add($"Vượt quá số tín chỉ tối đa ({hocKy.SoTinChiToiDa} tín chỉ)");

                var lopsDaDangKy = await _db.DangKys
                    .Where(d => d.UserId == userId && d.TrangThai == "Đã đăng ký")
                    .Include(d => d.LopHoc).ThenInclude(l => l.LichHocs)
                    .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan) // include HocPhan to check semester
                    .ToListAsync();

                foreach (var dk in lopsDaDangKy)
                {
                    // Only check schedule conflicts for classes in the same semester
                    var dkHocKyId = dk.LopHoc?.HocPhan?.HocKyId;
                    var newHocKyId = lopHoc.HocPhan?.HocKyId;
                    if (dkHocKyId != newHocKyId)
                        continue;

                    foreach (var lichMoi in lopHoc.LichHocs)
                    {
                        var trung = dk.LopHoc.LichHocs.Any(l =>
                            l.Thu == lichMoi.Thu &&
                            l.Ca == lichMoi.Ca &&
                            l.TrangThai != "Nghỉ");
                        if (trung)
                        {
                            lyDo.Add($"Trùng lịch với lớp {dk.LopHoc.MaLop} vào {lichMoi.Thu} {lichMoi.Ca}");
                            break;
                        }
                    }
                }

                // KIỂM TRA TIÊN QUYẾT
                var tienQuyets = await _db.HocPhanTienQuyets
                    .Where(h => h.HocPhanId == lopHoc.HocPhanId && h.IsBatBuoc)
                    .Include(h => h.MonTienQuyet)
                    .ToListAsync();

                var missingPrereqs = new List<string>();
                foreach (var tq in tienQuyets)
                {
                    // Sử dụng FK lưu trong entity nếu có
                    var monId = tq.HocPhanTienQuyetId;
                    if (monId == 0)
                    {
                        missingPrereqs.Add(tq.MonTienQuyet?.TenHP ?? $"(ID {tq.Id})");
                        continue;
                    }

                    var kq = await _db.KetQuaHocTaps
                        .FirstOrDefaultAsync(k => k.UserId == userId && k.HocPhanId == monId && k.DaQuaMon);
                    if (kq == null)
                    {
                        var mon = tq.MonTienQuyet?.TenHP ?? $"(ID {tq.HocPhanTienQuyetId})";
                        missingPrereqs.Add(mon);
                    }
                }

                if (missingPrereqs.Any())
                {
                    return Json(new
                    {
                        thanhCong = false,
                        thongBao = "Bạn chưa thỏa điều kiện tiên quyết",
                        lyDo = missingPrereqs
                    });
                }

                if (lyDo.Any())
                    return Json(new { thanhCong = false, thongBao = "Đăng ký thất bại", lyDo });

                var dangKy = new BTLWNC.Models.DangKy
                {
                    UserId = userId,
                    LopHocId = lopHocId,
                    ThoiGianDangKy = DateTime.UtcNow,
                    TrangThai = "Đã đăng ký"
                };
                _db.DangKys.Add(dangKy);

                // Cập nhật số sinh viên hiện tại và tín chỉ
                lopHoc.SoSVHienTai++;
                sinhVien.TongTinChiHienTai += lopHoc.HocPhan.SoTinChi;

                await _db.SaveChangesAsync();

                return Json(new
                {
                    thanhCong = true,
                    thongBao = $"Đăng ký lớp {lopHoc.MaLop} thành công!",
                    soChoConLai = lopHoc.SoSVMax - lopHoc.SoSVHienTai
                });
            }
            catch (DbUpdateException dbEx)
            {
                var baseMsg = dbEx.GetBaseException()?.Message ?? dbEx.Message;
                Console.Error.WriteLine("DangKyLop DbUpdateException: " + baseMsg);
                return Json(new { thanhCong = false, thongBao = "Lỗi máy chủ, vui lòng thử lại", chiTiet = baseMsg });
            }
            catch (Exception ex)
            {
                var baseMsg = ex.GetBaseException()?.Message ?? ex.Message;
                Console.Error.WriteLine("DangKyLop Exception: " + baseMsg);
                return Json(new { thanhCong = false, thongBao = "Lỗi máy chủ, vui lòng thử lại", chiTiet = baseMsg });
            }
        }

        // ====================================================
        // POST: /SinhVien/HuyDangKy (Ajax)
        // ====================================================
        [HttpPost]
        public async Task<IActionResult> HuyDangKy([FromBody] int dangKyId)
        {
            if (!KiemTraDangNhap())
                return Json(new { thanhCong = false, thongBao = "Phiên đăng nhập hết hạn" });

            var userId = LayUserId();
            var dangKy = await _db.DangKys
                .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan)
                .FirstOrDefaultAsync(d => d.Id == dangKyId && d.UserId == userId);

            if (dangKy == null)
                return Json(new { thanhCong = false, thongBao = "Không tìm thấy đăng ký" });

            if (dangKy.TrangThai == "Đã hủy")
                return Json(new { thanhCong = false, thongBao = "Học phần này đã được hủy trước đó" });

            dangKy.TrangThai = "Đã hủy";
            dangKy.ThoiGianHuy = DateTime.UtcNow;

            var lop = dangKy.LopHoc;
            if (lop.SoSVHienTai > 0) lop.SoSVHienTai--;

            var sinhVien = await _db.Users.FindAsync(userId);
            var soTinChi = lop.HocPhan.SoTinChi;
            if (sinhVien.TongTinChiHienTai >= soTinChi)
                sinhVien.TongTinChiHienTai -= soTinChi;

            await _db.SaveChangesAsync();

            return Json(new { thanhCong = true, thongBao = "Hủy học phần thành công" });
        }

        // ====================================================
        // GET: /SinhVien/HocPhanDaDangKy
        // ====================================================
        public async Task<IActionResult> HocPhanDaDangKy()
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");

            var userId = LayUserId();

            // Preload list of HocPhanIds that already have KetQuaHocTap for this student
            var hocPhanCoKetQua = await _db.KetQuaHocTaps
                .Where(k => k.UserId == userId)
                .Select(k => k.HocPhanId)
                .Distinct()
                .ToListAsync();

            // Load registrations and related navigation properties
            var dangKys = await _db.DangKys
                .Where(d => d.UserId == userId)
                .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan)
                .Include(d => d.LopHoc).ThenInclude(l => l.GiangVien)
                .Include(d => d.LopHoc).ThenInclude(l => l.LichHocs)
                .OrderByDescending(d => d.ThoiGianDangKy)
                .ToListAsync();

            // Map to view model, marking CoKetQua when appropriate
            var danhSach = dangKys.Select(d => new HocPhanDaDangKyViewModel
            {
                DangKyId = d.Id,
                LopHocId = d.LopHocId,
                MaLop = d.LopHoc.MaLop,
                TenLop = d.LopHoc.TenLop,
                MaHocPhan = d.LopHoc.HocPhan.MaHP,
                TenHocPhan = d.LopHoc.HocPhan.TenHP,
                SoTinChi = d.LopHoc.HocPhan.SoTinChi,
                TenGiangVien = d.LopHoc.GiangVien?.TenGV,
                TrangThai = d.TrangThai,
                ThoiGianDangKy = d.ThoiGianDangKy,
                LichHocs = d.LopHoc.LichHocs.Select(lh => new LichHocViewModel
                {
                    Thu = lh.Thu,
                    Tiet = lh.Tiet,
                    Ca = lh.Ca,
                    Phong = lh.Phong,
                    TrangThai = lh.TrangThai
                }).ToList(),
                CoKetQua = d.LopHoc.HocPhan != null && hocPhanCoKetQua.Contains(d.LopHoc.HocPhan.Id)
            }).ToList();

            // Cookie last visit for this page (student)
            ViewBag.LastVisit = GetLastVisitViewValue("HocPhanDaDangKy");
            SetLastVisitCookie("HocPhanDaDangKy");

            return View(danhSach);
        }

        // ====================================================
        // GET: /SinhVien/LichHocTuan
        // ====================================================
        [HttpGet]
        public IActionResult LichHocTuan()
        {
            // Redirect any request for the weekly schedule to the semester schedule.
            return RedirectToAction(nameof(LichHocKy));
        }

        // ====================================================
        // GET: /SinhVien/LichHocKy
        // ====================================================
        public async Task<IActionResult> LichHocKy()
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");

            var userId = LayUserId();
            var lichHoc = await _db.DangKys
                .Where(d => d.UserId == userId && d.TrangThai == "Đã đăng ký")
                .Include(d => d.LopHoc).ThenInclude(l => l.LichHocs)
                .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan)
                .Include(d => d.LopHoc).ThenInclude(l => l.GiangVien)
                .ToListAsync();

            // Cookie last visit for this page (student)
            ViewBag.LastVisit = GetLastVisitViewValue("LichHocKy");
            SetLastVisitCookie("LichHocKy");

            return View(lichHoc);
        }

        // ====================================================
        // GET: /SinhVien/KetQuaHocTap
        // ====================================================
        public async Task<IActionResult> KetQuaHocTap()
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");

            var userId = LayUserId();
            var ketQua = await _db.KetQuaHocTaps
                .Where(k => k.UserId == userId)
                .Include(k => k.HocKy)
                .OrderByDescending(k => k.HocKy.NgayBatDau)
                .ToListAsync();

            // Tính GPA
            var coGpa = ketQua.Where(k => k.DiemThang4.HasValue && k.SoTinChi > 0).ToList();
            if (coGpa.Any())
            {
                double tongTinChi = coGpa.Sum(k => k.SoTinChi);
                double tbc = coGpa.Sum(k => (double)k.DiemThang4.Value * k.SoTinChi) / tongTinChi;
                ViewBag.GPA = Math.Round(tbc, 2);
            }
            else
            {
                ViewBag.GPA = 0;
            }

            // Cookie last visit for this page (student)
            ViewBag.LastVisit = GetLastVisitViewValue("KetQuaHocTap");
            SetLastVisitCookie("KetQuaHocTap");

            return View(ketQua);
        }

        // ====================================================
        // GET: /SinhVien/ThongTin
        // ====================================================
        public async Task<IActionResult> ThongTin()
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");

            var userId = LayUserId();
            var user = await _db.Users.Include(u => u.Khoa).FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return NotFound();

            var vm = new SuaThongTinViewModel
            {
                Id = user.Id,
                HoTen = user.HoTen,
                Email = user.Email,
                SoDienThoai = user.SoDienThoai
            };
            return View(vm);
        }

        // ====================================================
        // POST: /SinhVien/ThongTin
        // ====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThongTin(SuaThongTinViewModel model)
        {
            if (!KiemTraDangNhap()) return RedirectToAction("DangNhap", "Account");

            if (!ModelState.IsValid) return View(model);

            var user = await _db.Users.FindAsync(model.Id);
            if (user == null) return NotFound();

            user.HoTen = model.HoTen;
            user.Email = model.Email;
            user.SoDienThoai = model.SoDienThoai;

            // Đổi mật khẩu nếu có nhập
            if (!string.IsNullOrWhiteSpace(model.MatKhauMoi))
            {
                if (!MatKhauHelper.KiemTra(model.MatKhauHienTai, user.PasswordHash))
                {
                    ModelState.AddModelError("MatKhauHienTai", "Mật khẩu hiện tại không đúng");
                    return View(model);
                }
                user.PasswordHash = MatKhauHelper.MaHoa(model.MatKhauMoi);
            }

            await _db.SaveChangesAsync();

            // Refresh authentication cookie với tên mới
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.HoTen ?? string.Empty),
                new Claim(ClaimTypes.Role, user.Role ?? string.Empty),
                new Claim("MaSV", user.MaSV ?? string.Empty),
                new Claim("MaAdmin", user.MaAdmin ?? string.Empty)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var props = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);

            TempData["ThanhCong"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("ThongTin");
        }

        // Helper chuyển thứ thành số
        private static int ConvertThu(string thu)
        {
            return thu switch
            {
                "Thứ 2" => 2,
                "Thứ 3" => 3,
                "Thứ 4" => 4,
                "Thứ 5" => 5,
                "Thứ 6" => 6,
                "Thứ 7" => 7,
                "Chủ nhật" => 8,
                _ => 9
            };
        }

        // --- Cookie helpers: lưu / đọc lần truy cập theo key riêng cho từng trang sinh viên ---
        private string GetLastVisitViewValue(string pageKey)
        {
            try
            {
                var cookieName = $"StudentLastVisit_{pageKey}";
                var cookie = Request.Cookies[cookieName];
                if (string.IsNullOrEmpty(cookie)) return "Chưa truy cập";
                if (DateTime.TryParse(cookie, out var dt))
                    return dt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");
                return "Chưa truy cập";
            }
            catch
            {
                return "Chưa truy cập";
            }
        }

        private void SetLastVisitCookie(string pageKey)
        {
            try
            {
                var cookieName = $"StudentLastVisit_{pageKey}";
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    Expires = DateTimeOffset.UtcNow.AddDays(30),
                    Secure = Request.IsHttps
                };
                Response.Cookies.Append(cookieName, DateTime.UtcNow.ToString("o"), cookieOptions);
            }
            catch
            {
                // ignore cookie failures
            }
        }

    }
}
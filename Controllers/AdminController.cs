using BTLWNC.Data;
using BTLWNC.Helpers;
using BTLWNC.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;

namespace BTLWNC.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _db;

        public AdminController(AppDbContext db)
        {
            _db = db;
        }

        // Use claims (cookie auth) instead of session
        private bool KiemTraAdmin()
            => User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");

        private string LayUserId()
            => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // --- Cookie helpers: lưu / đọc lần truy cập theo key riêng cho từng trang quản lý ---
        private string GetLastVisitViewValue(string pageKey)
        {
            try
            {
                var cookieName = $"AdminLastVisit_{pageKey}";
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
                var cookieName = $"AdminLastVisit_{pageKey}";
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    Expires = DateTimeOffset.UtcNow.AddDays(30),
                    Secure = Request.IsHttps
                };
                // Lưu thời gian theo UTC ở định dạng ISO 8601 để dễ parse lại
                Response.Cookies.Append(cookieName, DateTime.UtcNow.ToString("o"), cookieOptions);
            }
            catch
            {
                // ignore cookie failures
            }
        }

        // ===== Helper tạo SelectListItem cho danh sách học phần (dùng trong view thêm/sửa) =====
        private async Task<List<SelectListItem>> BuildHocPhanSelectListAsync(int? excludeId = null, List<int> selected = null)
        {
            selected ??= new List<int>();
            var items = await _db.HocPhans
                .Where(h => !excludeId.HasValue || h.Id != excludeId.Value)
                .OrderBy(h => h.MaHP)
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.MaHP} - {h.TenHP}",
                    Selected = selected.Contains(h.Id)
                })
                .ToListAsync();
            return items;
        }

        // ====================================================
        // Dashboard
        // ====================================================
        public async Task<IActionResult> Index()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            ViewBag.TongSinhVien = await _db.Users.CountAsync(u => u.Role == "SinhVien");
            ViewBag.TongHocPhan = await _db.HocPhans.CountAsync();
            ViewBag.TongLopHoc = await _db.LopHocs.CountAsync();
            ViewBag.TongDangKy = await _db.DangKys.CountAsync(d => d.TrangThai == "Đã đăng ký");
            ViewBag.TongGiangVien = await _db.GiangViens.CountAsync();
            ViewBag.TongKhoa = await _db.Khoas.CountAsync();

            ViewBag.TopHocPhan = await _db.DangKys
                .Where(d => d.TrangThai == "Đã đăng ký")
                .GroupBy(d => d.LopHoc.HocPhan.TenHP)
                .Select(g => new { TenHP = g.Key, SoLuong = g.Count() })
                .OrderByDescending(x => x.SoLuong)
                .Take(5)
                .ToListAsync();

            ViewBag.TopTruyCap = await _db.Users
                .Where(u => u.Role == "SinhVien")
                .OrderByDescending(u => u.SoLanTruyCap)
                .Take(10)
                .Select(u => new { u.MaSV, u.HoTen, u.SoLanTruyCap, u.LanTruyCapCuoi })
                .ToListAsync();

            return View();
        }

        // ============================================================
        // QUẢN LÝ NGƯỜI DÙNG
        // ============================================================
        public async Task<IActionResult> QuanLyNguoiDung(string tuKhoa, string role)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var query = _db.Users.Include(u => u.Khoa).AsQueryable();
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(u => u.HoTen.Contains(tuKhoa)
                    || (u.MaSV != null && u.MaSV.Contains(tuKhoa))
                    || (u.MaAdmin != null && u.MaAdmin.Contains(tuKhoa))
                    || u.Email.Contains(tuKhoa));
            if (!string.IsNullOrWhiteSpace(role))
                query = query.Where(u => u.Role == role);
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.Role = role;
            return View(await query.OrderBy(u => u.Role).ThenBy(u => u.HoTen).ToListAsync());
        }

        public async Task<IActionResult> SuaNguoiDung(string id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var user = await _db.Users.Include(u => u.Khoa).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();
            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa", user.KhoaId);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaNguoiDung(string Id, string HoTen, string Email,
            string SoDienThoai, string LopHanhChinh, int? KhoaId, string MatKhauMoi)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var user = await _db.Users.FindAsync(Id);
            if (user == null) return NotFound();

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(HoTen))
            { ModelState.AddModelError("HoTen", "Họ tên không được để trống"); hasError = true; }
            if (string.IsNullOrWhiteSpace(Email))
            { ModelState.AddModelError("Email", "Email không được để trống"); hasError = true; }
            else if (await _db.Users.AnyAsync(u => u.Email == Email && u.Id != Id))
            { ModelState.AddModelError("Email", "Email đã được sử dụng"); hasError = true; }

            if (hasError)
            {
                ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa", KhoaId);
                return View(user);
            }

            user.HoTen = HoTen; user.Email = Email;
            user.SoDienThoai = SoDienThoai; user.LopHanhChinh = LopHanhChinh;
            user.KhoaId = KhoaId;
            if (!string.IsNullOrWhiteSpace(MatKhauMoi))
                user.PasswordHash = MatKhauHelper.MaHoa(MatKhauMoi);

            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật người dùng thành công!";
            return RedirectToAction("PhanQuyen");
        }

        [HttpPost]
        public async Task<IActionResult> XoaNguoiDung(string id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var currentId = LayUserId();
            if (id == currentId) return Json(new { ok = false, msg = "Không thể xóa chính mình!" });
            var user = await _db.Users.FindAsync(id);
            if (user == null) return Json(new { ok = false, msg = "Không tìm thấy người dùng" });
            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // PHÂN QUYỀN
        // ============================================================
        public async Task<IActionResult> PhanQuyen(string tuKhoa, string role)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var query = _db.Users.Include(u => u.Khoa).AsQueryable();
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(u => u.HoTen.Contains(tuKhoa)
                    || (u.MaSV != null && u.MaSV.Contains(tuKhoa))
                    || (u.MaAdmin != null && u.MaAdmin.Contains(tuKhoa))
                    || u.Email.Contains(tuKhoa));
            if (!string.IsNullOrWhiteSpace(role))
                query = query.Where(u => u.Role == role);
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.Role = role;
            return View(await query.OrderBy(u => u.Role).ThenBy(u => u.HoTen).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> DoiRole(string userId, string role)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return Json(new { ok = false });
            user.Role = role;
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ KHOA
        // ============================================================
        public async Task<IActionResult> DanhSachKhoa(string tuKhoa)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachKhoa");
            SetLastVisitCookie("DanhSachKhoa");

            var query = _db.Khoas
                .Include(k => k.GiangViens)
                .Include(k => k.HocPhans)
                .Include(k => k.SinhViens)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                query = query.Where(k =>
                    k.TenKhoa.Contains(tuKhoa) ||
                    k.MaKhoa.Contains(tuKhoa) ||
                    (k.MoTa != null && k.MoTa.Contains(tuKhoa))
                );
            }

            ViewBag.TuKhoa = tuKhoa;
            return View(await query.OrderBy(k => k.TenKhoa).ToListAsync());
        }

        public IActionResult ThemKhoa()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            return View(new Khoa());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemKhoa(Khoa model)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            if (await _db.Khoas.AnyAsync(k => k.MaKhoa == model.MaKhoa))
                ModelState.AddModelError("MaKhoa", "Mã khoa đã tồn tại");
            if (!ModelState.IsValid) return View(model);
            _db.Khoas.Add(model);
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm khoa thành công!";
            return RedirectToAction("DanhSachKhoa");
        }

        public async Task<IActionResult> SuaKhoa(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var khoa = await _db.Khoas.FindAsync(id);
            if (khoa == null) return NotFound();
            return View(khoa);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaKhoa(Khoa model)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var khoa = await _db.Khoas.FindAsync(model.Id);
            if (khoa == null) return NotFound();
            khoa.MaKhoa = model.MaKhoa;
            khoa.TenKhoa = model.TenKhoa;
            khoa.MoTa = model.MoTa;
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật khoa thành công!";
            return RedirectToAction("DanhSachKhoa");
        }

        [HttpPost]
        public async Task<IActionResult> XoaKhoa(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var khoa = await _db.Khoas.FindAsync(id);
            if (khoa == null) return Json(new { ok = false });
            _db.Khoas.Remove(khoa);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ GIẢNG VIÊN
        // ============================================================
        public async Task<IActionResult> DanhSachGiangVien(string tuKhoa)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachGiangVien");
            SetLastVisitCookie("DanhSachGiangVien");

            // Include LopHocs so view can read gv.LopHocs.Count without lazy-loading issues
            var query = _db.GiangViens
                .Include(g => g.Khoa)
                .Include(g => g.LopHocs)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(g => g.TenGV.Contains(tuKhoa) || g.MaGV.Contains(tuKhoa));

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> ThemGiangVien()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemGiangVien(string MaGV, string TenGV,
            string Email, int? KhoaId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(MaGV))
            { ModelState.AddModelError("MaGV", "Mã giảng viên không được để trống"); hasError = true; }
            else if (await _db.GiangViens.AnyAsync(g => g.MaGV == MaGV))
            { ModelState.AddModelError("MaGV", "Mã giảng viên đã tồn tại"); hasError = true; }

            if (string.IsNullOrWhiteSpace(TenGV))
            { ModelState.AddModelError("TenGV", "Tên giảng viên không được để trống"); hasError = true; }

            if (string.IsNullOrWhiteSpace(Email))
            { ModelState.AddModelError("Email", "Email không được để trống"); hasError = true; }
            else if (await _db.GiangViens.AnyAsync(g => g.Email == Email))
            { ModelState.AddModelError("Email", "Email đã được sử dụng"); hasError = true; }

            if (KhoaId == null)
            { ModelState.AddModelError("KhoaId", "Vui lòng chọn khoa"); hasError = true; }

            if (hasError)
            {
                ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
                ViewBag.MaGV = MaGV; ViewBag.TenGV = TenGV;
                ViewBag.Email = Email; ViewBag.KhoaId = KhoaId;
                return View();
            }

            _db.GiangViens.Add(new GiangVien
            {
                MaGV = MaGV,
                TenGV = TenGV,
                Email = Email,
                KhoaId = KhoaId.Value
            });
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm giảng viên thành công!";
            return RedirectToAction("DanhSachGiangVien");
        }

        public async Task<IActionResult> SuaGiangVien(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var gv = await _db.GiangViens.FindAsync(id);
            if (gv == null) return NotFound();
            ViewBag.DanhSachKhoa = new SelectList(
                await _db.Khoas.ToListAsync(), "Id", "TenKhoa", gv.KhoaId);
            return View(gv);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaGiangVien(int Id, string MaGV, string TenGV,
            string Email, int? KhoaId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var gv = await _db.GiangViens.FindAsync(Id);
            if (gv == null) return NotFound();

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(MaGV))
            { ModelState.AddModelError("MaGV", "Mã giảng viên không được để trống"); hasError = true; }
            if (string.IsNullOrWhiteSpace(TenGV))
            { ModelState.AddModelError("TenGV", "Tên giảng viên không được để trống"); hasError = true; }
            if (string.IsNullOrWhiteSpace(Email))
            { ModelState.AddModelError("Email", "Email không được để trống"); hasError = true; }
            if (KhoaId == null)
            { ModelState.AddModelError("KhoaId", "Vui lòng chọn khoa"); hasError = true; }

            if (hasError)
            {
                ViewBag.DanhSachKhoa = new SelectList(
                    await _db.Khoas.ToListAsync(), "Id", "TenKhoa", KhoaId);
                return View(gv);
            }

            gv.MaGV = MaGV;
            gv.TenGV = TenGV;
            gv.Email = Email;
            gv.KhoaId = KhoaId.Value;
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật giảng viên thành công!";
            return RedirectToAction("DanhSachGiangVien");
        }

        [HttpPost]
        public async Task<IActionResult> XoaGiangVien(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var gv = await _db.GiangViens.FindAsync(id);
            if (gv == null) return Json(new { ok = false });
            _db.GiangViens.Remove(gv);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ HỌC KỲ
        // ============================================================
        public async Task<IActionResult> DanhSachHocKy(string tuKhoa)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachHocKy");
            SetLastVisitCookie("DanhSachHocKy");

            var query = _db.HocKys.AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                query = query.Where(h => h.TenHocKy.Contains(tuKhoa) || h.MaHocKy.Contains(tuKhoa));
            }

            ViewBag.TuKhoa = tuKhoa;
            return View(await query.OrderByDescending(h => h.NgayBatDau).ToListAsync());
        }

        public IActionResult ThemHocKy()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            return View(new HocKy());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemHocKy(HocKy model)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            if (!ModelState.IsValid) return View(model);
            _db.HocKys.Add(model);
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm học kỳ thành công!";
            return RedirectToAction("DanhSachHocKy");
        }

        public async Task<IActionResult> SuaHocKy(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var hk = await _db.HocKys.FindAsync(id);
            if (hk == null) return NotFound();
            return View(hk);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaHocKy(HocKy model)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var hk = await _db.HocKys.FindAsync(model.Id);
            if (hk == null) return NotFound();
            hk.MaHocKy = model.MaHocKy; hk.TenHocKy = model.TenHocKy;
            hk.NgayBatDau = model.NgayBatDau; hk.NgayKetThuc = model.NgayKetThuc;
            hk.SoTinChiToiThieu = model.SoTinChiToiThieu; hk.SoTinChiToiDa = model.SoTinChiToiDa;
            hk.DangHoatDong = model.DangHoatDong;
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật học kỳ thành công!";
            return RedirectToAction("DanhSachHocKy");
        }

        [HttpPost]
        public async Task<IActionResult> XoaHocKy(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var hk = await _db.HocKys.FindAsync(id);
            if (hk == null) return Json(new { ok = false });
            _db.HocKys.Remove(hk);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ HỌC PHẦN
        // ============================================================
        public async Task<IActionResult> DanhSachHocPhan(string tuKhoa, int? khoaId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachHocPhan");
            SetLastVisitCookie("DanhSachHocPhan");

            var query = _db.HocPhans
                .Include(h => h.Khoa)
                .Include(h => h.HocKy)
                .Include(h => h.HocPhanTienQuyets)
                    .ThenInclude(ht => ht.MonTienQuyet)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(h => h.TenHP.Contains(tuKhoa) || h.MaHP.Contains(tuKhoa));
            if (khoaId.HasValue)
                query = query.Where(h => h.KhoaId == khoaId);

            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
            return View(await query.OrderBy(h => h.MaHP).ToListAsync());
        }

        public async Task<IActionResult> ThemHocPhan()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
            ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy");
            ViewBag.HocPhanTienQuyets = new MultiSelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemHocPhan(string MaHP, string TenHP, int? SoTinChi,
            int? KhoaId, int? HocKyId, List<int> HocPhanTienQuyetIds)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(MaHP))
            { ModelState.AddModelError("MaHP", "Mã học phần không được để trống"); hasError = true; }
            else if (await _db.HocPhans.AnyAsync(h => h.MaHP == MaHP))
            { ModelState.AddModelError("MaHP", "Mã học phần đã tồn tại"); hasError = true; }

            if (string.IsNullOrWhiteSpace(TenHP))
            { ModelState.AddModelError("TenHP", "Tên học phần không được để trống"); hasError = true; }

            if (SoTinChi == null || SoTinChi < 1 || SoTinChi > 10)
            { ModelState.AddModelError("SoTinChi", "Số tín chỉ phải từ 1 đến 10"); hasError = true; }

            if (KhoaId == null)
            { ModelState.AddModelError("KhoaId", "Vui lòng chọn khoa"); hasError = true; }

            if (hasError)
            {
                // repopulate selects before returning view
                ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
                ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy");
                ViewBag.MaHP = MaHP; ViewBag.TenHP = TenHP; ViewBag.SoTinChi = SoTinChi;
                ViewBag.KhoaId = KhoaId; ViewBag.HocKyId = HocKyId;
                ViewBag.HocPhanTienQuyets = new MultiSelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP", HocPhanTienQuyetIds);
                return View();
            }

            var hp = new HocPhan
            {
                MaHP = MaHP,
                TenHP = TenHP,
                SoTinChi = SoTinChi.Value,
                KhoaId = KhoaId.Value,
                HocKyId = HocKyId
            };
            _db.HocPhans.Add(hp);
            await _db.SaveChangesAsync();

            // Handle tiền quyết
            if (HocPhanTienQuyetIds != null && HocPhanTienQuyetIds.Any())
            {
                foreach (var tqId in HocPhanTienQuyetIds)
                {
                    _db.HocPhanTienQuyets.Add(new HocPhanTienQuyet
                    {
                        HocPhanId = hp.Id,
                        HocPhanTienQuyetId = tqId,
                        IsBatBuoc = true
                    });
                }
                await _db.SaveChangesAsync();
            }

            TempData["ThanhCong"] = "Thêm học phần thành công!";
            return RedirectToAction("DanhSachHocPhan");
        }

        public async Task<IActionResult> SuaHocPhan(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            var hp = await _db.HocPhans
                .Include(h => h.HocPhanTienQuyets)
                    .ThenInclude(tq => tq.MonTienQuyet)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hp == null) return NotFound();

            var selected = hp.HocPhanTienQuyets.Select(tq => tq.HocPhanTienQuyetId).ToList();
            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa", hp.KhoaId);
            ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy", hp.HocKyId);
            ViewBag.HocPhanTienQuyets = new MultiSelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP", selected);

            var prereqText = hp.HocPhanTienQuyets != null && hp.HocPhanTienQuyets.Any()
                ? string.Join(", ", hp.HocPhanTienQuyets
                    .Select(t => t.MonTienQuyet?.TenHP)
                    .Where(n => !string.IsNullOrEmpty(n)))
                : "";
            ViewBag.HocPhanTienQuyetText = prereqText;

            return View(hp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaHocPhan(int Id, string MaHP, string TenHP,
            int SoTinChi, int KhoaId, int? HocKyId, List<int> HocPhanTienQuyetIds)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var hp = await _db.HocPhans.FindAsync(Id);
            if (hp == null) return NotFound();

            hp.MaHP = MaHP; hp.TenHP = TenHP; hp.SoTinChi = SoTinChi;
            hp.KhoaId = KhoaId; hp.HocKyId = HocKyId;

            // Remove existing prereqs
            var existed = _db.HocPhanTienQuyets.Where(t => t.HocPhanId == hp.Id);
            _db.HocPhanTienQuyets.RemoveRange(existed);
            await _db.SaveChangesAsync();

            if (HocPhanTienQuyetIds != null && HocPhanTienQuyetIds.Any())
            {
                foreach (var tqId in HocPhanTienQuyetIds)
                {
                    _db.HocPhanTienQuyets.Add(new HocPhanTienQuyet
                    {
                        HocPhanId = hp.Id,
                        HocPhanTienQuyetId = tqId,
                        IsBatBuoc = true
                    });
                }
            }

            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật học phần thành công!";
            return RedirectToAction("DanhSachHocPhan");
        }

        [HttpPost]
        public async Task<IActionResult> XoaHocPhan(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });

            var hp = await _db.HocPhans
                .Include(h => h.HocPhanTienQuyets)
                .Include(h => h.LopHocs)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hp == null) return Json(new { ok = false });

            if (hp.LopHocs != null && hp.LopHocs.Any())
                return Json(new { ok = false, msg = "Có lớp học liên quan" });

            var hasKetQua = await _db.KetQuaHocTaps.AnyAsync(k => k.HocPhanId == id);
            if (hasKetQua)
                return Json(new { ok = false, msg = "Có kết quả học tập liên quan" });

            var tq = _db.HocPhanTienQuyets.Where(t => t.HocPhanId == id || t.HocPhanTienQuyetId == id);
            _db.HocPhanTienQuyets.RemoveRange(tq);

            _db.HocPhans.Remove(hp);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }


        // ============================================================
        // QUẢN LÝ LỚP HỌC
        // ============================================================
        public async Task<IActionResult> DanhSachLopHoc(string tuKhoa, int? hocPhanId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachLopHoc");
            SetLastVisitCookie("DanhSachLopHoc");

            var query = _db.LopHocs
                .Include(l => l.HocPhan).Include(l => l.GiangVien)
                .Include(l => l.LichHocs).Include(l => l.DangKys)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(l => l.MaLop.Contains(tuKhoa) || l.TenLop.Contains(tuKhoa));
            if (hocPhanId.HasValue)
                query = query.Where(l => l.HocPhanId == hocPhanId);
            ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP");
            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> ThemLopHoc()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP");
            ViewBag.DanhSachGiangVien = new SelectList(await _db.GiangViens.ToListAsync(), "Id", "TenGV");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemLopHoc(string MaLop, string TenLop, int? HocPhanId,
            int? GiangVienId, string HinhThuc, int SoSVMin, int SoSVMax)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(MaLop))
            { ModelState.AddModelError("MaLop", "Mã lớp không được để trống"); hasError = true; }
            else if (await _db.LopHocs.AnyAsync(l => l.MaLop == MaLop))
            { ModelState.AddModelError("MaLop", "Mã lớp đã tồn tại"); hasError = true; }

            if (string.IsNullOrWhiteSpace(TenLop))
            { ModelState.AddModelError("TenLop", "Tên lớp không được để trống"); hasError = true; }

            if (HocPhanId == null)
            { ModelState.AddModelError("HocPhanId", "Vui lòng chọn học phần"); hasError = true; }

            if (GiangVienId == null)
            { ModelState.AddModelError("GiangVienId", "Vui lòng chọn giảng viên"); hasError = true; }

            if (string.IsNullOrWhiteSpace(HinhThuc))
            { ModelState.AddModelError("HinhThuc", "Vui lòng chọn hình thức"); hasError = true; }

            if (hasError)
            {
                ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP");
                ViewBag.DanhSachGiangVien = new SelectList(await _db.GiangViens.ToListAsync(), "Id", "TenGV");
                ViewBag.MaLop = MaLop; ViewBag.TenLop = TenLop;
                ViewBag.HocPhanId = HocPhanId; ViewBag.GiangVienId = GiangVienId;
                ViewBag.SoSVMin = SoSVMin; ViewBag.SoSVMax = SoSVMax;
                return View();
            }

            _db.LopHocs.Add(new LopHoc
            {
                MaLop = MaLop,
                TenLop = TenLop,
                HinhThuc = HinhThuc,
                HocPhanId = HocPhanId.Value,
                GiangVienId = GiangVienId.Value,
                SoSVMin = SoSVMin,
                SoSVMax = SoSVMax
            });
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm lớp học thành công!";
            return RedirectToAction("DanhSachLopHoc");
        }

        public async Task<IActionResult> SuaLopHoc(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var lop = await _db.LopHocs.FindAsync(id);
            if (lop == null) return NotFound();
            ViewBag.DanhSachHocPhan = new SelectList(
                await _db.HocPhans.ToListAsync(), "Id", "TenHP", lop.HocPhanId);
            ViewBag.DanhSachGiangVien = new SelectList(
                await _db.GiangViens.ToListAsync(), "Id", "TenGV", lop.GiangVienId);
            return View(lop);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaLopHoc(int Id, string MaLop, string TenLop,
            int HocPhanId, int GiangVienId, string HinhThuc, int SoSVMin, int SoSVMax)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var lop = await _db.LopHocs.FindAsync(Id);
            if (lop == null) return NotFound();
            lop.MaLop = MaLop; lop.TenLop = TenLop; lop.HinhThuc = HinhThuc;
            lop.HocPhanId = HocPhanId; lop.GiangVienId = GiangVienId;
            lop.SoSVMin = SoSVMin; lop.SoSVMax = SoSVMax;
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật lớp học thành công!";
            return RedirectToAction("DanhSachLopHoc");
        }

        [HttpPost]
        public async Task<IActionResult> XoaLopHoc(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var lop = await _db.LopHocs.FindAsync(id);
            if (lop == null) return Json(new { ok = false });
            _db.LopHocs.Remove(lop);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ LỊCH HỌC
        // ============================================================
        public async Task<IActionResult> DanhSachLichHoc(int? lopHocId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachLichHoc");
            SetLastVisitCookie("DanhSachLichHoc");

            var query = _db.LichHocs
                .Include(l => l.LopHoc).ThenInclude(l => l.HocPhan)
                .AsQueryable();
            if (lopHocId.HasValue)
                query = query.Where(l => l.LopHocId == lopHocId);
            ViewBag.DanhSachLopHoc = new SelectList(await _db.LopHocs.ToListAsync(), "Id", "MaLop");
            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> ThemLichHoc()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            ViewBag.DanhSachLopHoc = new SelectList(
                await _db.LopHocs.Include(l => l.HocPhan).ToListAsync(), "Id", "MaLop");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemLichHoc(int? LopHocId, string Thu, string Tiet,
            string Ca, string Phong, int Tuan, string TrangThai, DateTime? NgayHocBu)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            bool hasError = false;
            if (LopHocId == null)
            { ModelState.AddModelError("LopHocId", "Vui lòng chọn lớp học"); hasError = true; }
            if (string.IsNullOrWhiteSpace(Thu))
            { ModelState.AddModelError("Thu", "Vui lòng chọn thứ"); hasError = true; }
            if (string.IsNullOrWhiteSpace(Tiet))
            { ModelState.AddModelError("Tiet", "Vui lòng chọn tiết"); hasError = true; }
            if (string.IsNullOrWhiteSpace(Phong))
            { ModelState.AddModelError("Phong", "Phòng học không được để trống"); hasError = true; }

            if (hasError)
            {
                ViewBag.DanhSachLopHoc = new SelectList(
                    await _db.LopHocs.ToListAsync(), "Id", "MaLop");
                ViewBag.LopHocId = LopHocId; ViewBag.Phong = Phong;
                return View();
            }

            _db.LichHocs.Add(new LichHoc
            {
                LopHocId = LopHocId.Value,
                Thu = Thu,
                Tiet = Tiet,
                Ca = Ca ?? "Sáng",
                Phong = Phong,
                Tuan = Tuan,
                TrangThai = TrangThai ?? "Bình thường",
                NgayHocBu = TrangThai == "Học bù" ? NgayHocBu : null
            });
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm lịch học thành công!";
            return RedirectToAction("DanhSachLichHoc");
        }

        public async Task<IActionResult> SuaLichHoc(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var lich = await _db.LichHocs.FindAsync(id);
            if (lich == null) return NotFound();
            ViewBag.DanhSachLopHoc = new SelectList(
                await _db.LopHocs.ToListAsync(), "Id", "MaLop", lich.LopHocId);
            return View(lich);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaLichHoc(int Id, int LopHocId, string Thu,
            string Tiet, string Ca, string Phong, int Tuan, string TrangThai, DateTime? NgayHocBu)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var lich = await _db.LichHocs.FindAsync(Id);
            if (lich == null) return NotFound();
            lich.LopHocId = LopHocId; lich.Thu = Thu; lich.Tiet = Tiet;
            lich.Ca = Ca; lich.Phong = Phong; lich.Tuan = Tuan;
            lich.TrangThai = TrangThai;
            lich.NgayHocBu = TrangThai == "Học bù" ? NgayHocBu : null;
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật lịch học thành công!";
            return RedirectToAction("DanhSachLichHoc");
        }

        [HttpPost]
        public async Task<IActionResult> XoaLichHoc(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var lich = await _db.LichHocs.FindAsync(id);
            if (lich == null) return Json(new { ok = false });
            _db.LichHocs.Remove(lich);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ ĐĂNG KÝ
        // ============================================================
        public async Task<IActionResult> DanhSachDangKy(string tuKhoa, string trangThai)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachDangKy");
            SetLastVisitCookie("DanhSachDangKy");

            var query = _db.DangKys
                .Include(d => d.SinhVien)
                .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(d => d.SinhVien.MaSV.Contains(tuKhoa)
                                      || d.SinhVien.HoTen.Contains(tuKhoa));
            if (!string.IsNullOrWhiteSpace(trangThai))
                query = query.Where(d => d.TrangThai == trangThai);
            ViewBag.TrangThai = trangThai;
            return View(await query.OrderByDescending(d => d.ThoiGianDangKy).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> XoaDangKy(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var dk = await _db.DangKys
                .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (dk == null) return Json(new { ok = false, msg = "Không tìm thấy" });

            if (dk.TrangThai == "Đã hủy") return Json(new { ok = false, msg = "Đã hủy" });

            // decrease current student count and total credits
            dk.LopHoc.SoSVHienTai = Math.Max(0, dk.LopHoc.SoSVHienTai - 1);
            var sv = await _db.Users.FindAsync(dk.UserId);
            if (sv != null)
            {
                var soTC = dk.LopHoc.HocPhan?.SoTinChi ?? 0;
                sv.TongTinChiHienTai = Math.Max(0, sv.TongTinChiHienTai - soTC);
            }

            // soft delete: set registration to "Đã hủy" instead of removing
            dk.TrangThai = "Đã hủy";
            dk.ThoiGianHuy = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        [HttpPost]
        public async Task<IActionResult> DoiTrangThaiDangKy(int id, string trangThai)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var dk = await _db.DangKys
                .Include(d => d.LopHoc).ThenInclude(l => l.HocPhan)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (dk == null) return Json(new { ok = false });
            dk.TrangThai = trangThai;
            if (trangThai == "Đã hủy") dk.ThoiGianHuy = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ============================================================
        // QUẢN LÝ KẾT QUẢ HỌC TẬP
        // ============================================================
        public async Task<IActionResult> DanhSachKetQua(string maSV, int? hocKyId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachKetQua");
            SetLastVisitCookie("DanhSachKetQua");

            var query = _db.KetQuaHocTaps
                .Include(k => k.SinhVien)
                .Include(k => k.HocKy)
                .Include(k => k.HocPhan)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(maSV))
                query = query.Where(k => k.SinhVien.MaSV == maSV || k.SinhVien.HoTen.Contains(maSV));
            if (hocKyId.HasValue)
                query = query.Where(k => k.HocKyId == hocKyId);

            ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy");
            return View(await query.OrderByDescending(k => k.NgayCapNhat).ToListAsync());
        }

        public async Task<IActionResult> ThemKetQua()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            ViewBag.DanhSachSinhVien = new SelectList(await _db.Users.Where(u => u.Role == "SinhVien").ToListAsync(), "Id", "HoTen");
            ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP");
            ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy");
            return View(new KetQuaHocTap());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemKetQua(string UserId, int? HocPhanId, int? HocKyId,
            decimal? DiemThang10, decimal? DiemThang4, string DiemChu, bool DaQuaMon = false, string GhiChu = "")
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(UserId))
            {
                ModelState.AddModelError("UserId", "Vui lòng chọn sinh viên");
                hasError = true;
            }
            if (!HocPhanId.HasValue || HocPhanId.Value == 0)
            {
                ModelState.AddModelError("HocPhanId", "Vui lòng chọn học phần");
                hasError = true;
            }
            if (!HocKyId.HasValue || HocKyId.Value == 0)
            {
                ModelState.AddModelError("HocKyId", "Vui lòng chọn học kỳ");
                hasError = true;
            }

            if (hasError)
            {
                ViewBag.DanhSachSinhVien = new SelectList(await _db.Users.Where(u => u.Role == "SinhVien").ToListAsync(), "Id", "HoTen");
                ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP");
                ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy");

                var vm = new KetQuaHocTap
                {
                    UserId = UserId,
                    HocPhanId = HocPhanId ?? 0,
                    HocKyId = HocKyId ?? 0,
                    DiemThang10 = DiemThang10,
                    DiemThang4 = DiemThang4,
                    DiemChu = DiemChu,
                    DaQuaMon = DaQuaMon,
                    GhiChu = GhiChu
                };
                return View(vm);
            }

            var hp = await _db.HocPhans.FindAsync(HocPhanId.Value);

            // Normalize/derive score fields
            var diem4 = DiemThang4;
            if (!diem4.HasValue && DiemThang10.HasValue)
                diem4 = Convert10To4(DiemThang10);

            var diemChuFinal = string.IsNullOrWhiteSpace(DiemChu) ? ComputeDiemChu(diem4) : DiemChu;
            var passed = IsPassed(diem4);

            var kq = new KetQuaHocTap
            {
                UserId = UserId,
                HocPhanId = HocPhanId.Value,
                HocKyId = HocKyId.Value,
                MaHocPhan = hp?.MaHP ?? "",
                TenHocPhan = hp?.TenHP ?? "",
                SoTinChi = hp?.SoTinChi ?? 0,
                DiemThang10 = DiemThang10,
                DiemThang4 = diem4,
                DiemChu = diemChuFinal,
                DaQuaMon = passed,
                GhiChu = GhiChu,
                NgayCapNhat = DateTime.UtcNow
            };

            _db.KetQuaHocTaps.Add(kq);
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm kết quả thành công!";
            return RedirectToAction("DanhSachKetQua");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaKetQua(int Id, string UserId, int HocPhanId, int HocKyId,
            decimal? DiemThang10, decimal? DiemThang4, string DiemChu, bool DaQuaMon = false, string GhiChu = "")
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            var kq = await _db.KetQuaHocTaps.FindAsync(Id);
            if (kq == null) return NotFound();

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(UserId))
            {
                ModelState.AddModelError("UserId", "Vui lòng chọn sinh viên");
                hasError = true;
            }
            if (HocPhanId == 0)
            {
                ModelState.AddModelError("HocPhanId", "Vui lòng chọn học phần");
                hasError = true;
            }
            if (HocKyId == 0)
            {
                ModelState.AddModelError("HocKyId", "Vui lòng chọn học kỳ");
                hasError = true;
            }

            if (hasError)
            {
                ViewBag.DanhSachSinhVien = new SelectList(await _db.Users.Where(u => u.Role == "SinhVien").ToListAsync(), "Id", "HoTen", UserId);
                ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.ToListAsync(), "Id", "TenHP", HocPhanId);
                ViewBag.DanhSachHocKy = new SelectList(await _db.HocKys.ToListAsync(), "Id", "TenHocKy", HocKyId);
                return View(kq);
            }

            // If hoc phan changed, refresh display fields
            if (kq.HocPhanId != HocPhanId)
            {
                var hp = await _db.HocPhans.FindAsync(HocPhanId);
                kq.HocPhanId = HocPhanId;
                kq.MaHocPhan = hp?.MaHP ?? "";
                kq.TenHocPhan = hp?.TenHP ?? "";
                kq.SoTinChi = hp?.SoTinChi ?? 0;
            }

            // Update numeric scores
            kq.DiemThang10 = DiemThang10;
            kq.DiemThang4 = DiemThang4;

            // If DiemThang4 not provided but DiemThang10 is, derive it
            if (!kq.DiemThang4.HasValue && kq.DiemThang10.HasValue)
            {
                kq.DiemThang4 = Convert10To4(kq.DiemThang10);
            }

            // Determine DiemChu and pass/fail from provided values if needed
            kq.DiemChu = string.IsNullOrWhiteSpace(DiemChu) ? ComputeDiemChu(kq.DiemThang4) : DiemChu;
            kq.DaQuaMon = IsPassed(kq.DiemThang4);

            // Update remaining fields
            kq.UserId = UserId;
            kq.HocKyId = HocKyId;
            kq.GhiChu = GhiChu;
            kq.NgayCapNhat = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật kết quả thành công!";
            return RedirectToAction("DanhSachKetQua");
        }

        // New: Xóa kết quả học tập — xử lý POST từ view (application/x-www-form-urlencoded)
        [HttpPost]
        public async Task<IActionResult> XoaKetQua(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var kq = await _db.KetQuaHocTaps.FindAsync(id);
            if (kq == null) return Json(new { ok = false });

            // If you need to update other dependent data (credits, counters) do it here.
            // Example: if the system keeps track of "passed credits" somewhere, update it.
            // Currently there is no dedicated passed-credit field on Users, so simply remove the record.

            _db.KetQuaHocTaps.Remove(kq);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // Helper: convert 10-point to 4-point scale (linear), rounded to 2 decimals.
        private static decimal? Convert10To4(decimal? diem10)
        {
            if (!diem10.HasValue) return null;
            var v = Math.Round((double)diem10.Value / 10.0 * 4.0, 2);
            return (decimal)v;
        }

        // Helper: compute letter grade from 4-point score (fallback mapping).
        private static string ComputeDiemChu(decimal? diem4)
        {
            if (!diem4.HasValue) return null;
            var d = (double)diem4.Value;
            if (d >= 3.6) return "A";
            if (d >= 3.5) return "B+";
            if (d >= 3.0) return "B";
            if (d >= 2.5) return "C+";
            if (d >= 2.0) return "C";
            if (d >= 1.5) return "D+";
            if (d >= 1.0) return "D";
            return "F";
        }

        // Helper: pass if 4-point score >= 1.0
        private static bool IsPassed(decimal? diem4)
        {
            if (!diem4.HasValue) return false;
            return (double)diem4.Value >= 1.0;
        }

        [HttpGet]
        public async Task<IActionResult> SuaKetQua(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            var kq = await _db.KetQuaHocTaps
                .Include(k => k.SinhVien)
                .Include(k => k.HocPhan)
                .Include(k => k.HocKy)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (kq == null) return NotFound();

            return View(kq); // returns Views/Admin/SuaKetQua.cshtml with model
        }

        // GET: /Admin/DanhSachSinhVien
        public async Task<IActionResult> DanhSachSinhVien(string tuKhoa, int? khoaId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // Cookie last visit for this page
            ViewBag.LastVisit = GetLastVisitViewValue("DanhSachSinhVien");
            SetLastVisitCookie("DanhSachSinhVien");

            var query = _db.Users
                .Where(u => u.Role == "SinhVien")
                .Include(u => u.Khoa)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                query = query.Where(u =>
                    u.HoTen.Contains(tuKhoa) ||
                    (u.MaSV != null && u.MaSV.Contains(tuKhoa)) ||
                    (u.Email != null && u.Email.Contains(tuKhoa)));

            if (khoaId.HasValue)
                query = query.Where(u => u.KhoaId == khoaId.Value);

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa", khoaId);
            return View(await query.OrderBy(u => u.MaSV).ThenBy(u => u.HoTen).ToListAsync());
        }

        // POST: /Admin/XoaSinhVien
        [HttpPost]
        public async Task<IActionResult> XoaSinhVien(string id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });

            // Use claims-based helper (LayUserId) — session not used in app authentication.
            var currentId = LayUserId();
            if (id == currentId) return Json(new { ok = false, msg = "Không thể xóa chính mình!" });

            var user = await _db.Users
                .Include(u => u.DangKys)
                    .ThenInclude(d => d.LopHoc)
                        .ThenInclude(l => l.HocPhan)
                .Include(u => u.KetQuaHocTaps)
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == "SinhVien");

            if (user == null) return Json(new { ok = false, msg = "Không tìm thấy sinh viên" });

            // Remove registrations (dang ky): adjust class current count and student's credits if needed,
            // then delete registration rows.
            if (user.DangKys != null && user.DangKys.Any())
            {
                foreach (var dk in user.DangKys.ToList())
                {
                    if (dk.TrangThai == "Đã đăng ký" && dk.LopHoc != null)
                    {
                        dk.LopHoc.SoSVHienTai = Math.Max(0, dk.LopHoc.SoSVHienTai - 1);
                        var soTC = dk.LopHoc.HocPhan?.SoTinChi ?? 0;
                        user.TongTinChiHienTai = Math.Max(0, user.TongTinChiHienTai - soTC);
                    }

                    _db.DangKys.Remove(dk);
                }
            }

            // Remove academic results (if any)
            if (user.KetQuaHocTaps != null && user.KetQuaHocTaps.Any())
            {
                _db.KetQuaHocTaps.RemoveRange(user.KetQuaHocTaps);
            }

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // ===== Quản lý Học phần tiền quyết (CRUD) =====
        // Note: paste these methods inside the AdminController class.

        public async Task<IActionResult> DanhSachTienQuyet(int? hocPhanId)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            var query = _db.HocPhanTienQuyets
                .Include(t => t.HocPhan)
                .Include(t => t.MonTienQuyet)
                .AsQueryable();

            if (hocPhanId.HasValue)
                query = query.Where(t => t.HocPhanId == hocPhanId.Value);

            ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", hocPhanId);
            return View(await query.OrderBy(t => t.HocPhan.MaHP).ThenBy(t => t.MonTienQuyet.MaHP).ToListAsync());
        }

        public async Task<IActionResult> ThemTienQuyet()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP");
            ViewBag.DanhSachMon = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP");
            return View(new HocPhanTienQuyet());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemTienQuyet(int HocPhanId, int HocPhanTienQuyetId, bool IsBatBuoc = true)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            // basic validation
            if (HocPhanId == HocPhanTienQuyetId)
            {
                ModelState.AddModelError("", "Học phần và học phần tiền quyết không được trùng nhau");
            }
            if (!await _db.HocPhans.AnyAsync(h => h.Id == HocPhanId))
                ModelState.AddModelError("", "Học phần chính không tồn tại");
            if (!await _db.HocPhans.AnyAsync(h => h.Id == HocPhanTienQuyetId))
                ModelState.AddModelError("", "Học phần tiền quyết không tồn tại");

            if (await _db.HocPhanTienQuyets.AnyAsync(t => t.HocPhanId == HocPhanId && t.HocPhanTienQuyetId == HocPhanTienQuyetId))
                ModelState.AddModelError("", "Tiền quyết đã tồn tại cho học phần này");

            if (!ModelState.IsValid)
            {
                ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", HocPhanId);
                ViewBag.DanhSachMon = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", HocPhanTienQuyetId);
                return View(new HocPhanTienQuyet { HocPhanId = HocPhanId, HocPhanTienQuyetId = HocPhanTienQuyetId, IsBatBuoc = IsBatBuoc });
            }

            var tq = new HocPhanTienQuyet
            {
                HocPhanId = HocPhanId,
                HocPhanTienQuyetId = HocPhanTienQuyetId,
                IsBatBuoc = IsBatBuoc
            };

            _db.HocPhanTienQuyets.Add(tq);
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm tiền quyết thành công!";
            return RedirectToAction("DanhSachTienQuyet");
        }

        public async Task<IActionResult> SuaTienQuyet(int id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var tq = await _db.HocPhanTienQuyets.FindAsync(id);
            if (tq == null) return NotFound();
            ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", tq.HocPhanId);
            ViewBag.DanhSachMon = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", tq.HocPhanTienQuyetId);
            return View(tq);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaTienQuyet(int Id, int HocPhanId, int HocPhanTienQuyetId, bool IsBatBuoc = true)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            var tq = await _db.HocPhanTienQuyets.FindAsync(Id);
            if (tq == null) return NotFound();

            if (HocPhanId == HocPhanTienQuyetId)
                ModelState.AddModelError("", "Học phần và học phần tiền quyết không được trùng nhau");

            if (await _db.HocPhanTienQuyets.AnyAsync(x => x.Id != Id && x.HocPhanId == HocPhanId && x.HocPhanTienQuyetId == HocPhanTienQuyetId))
                ModelState.AddModelError("", "Tiền quyết trùng với mục đã tồn tại");

            if (!ModelState.IsValid)
            {
                ViewBag.DanhSachHocPhan = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", HocPhanId);
                ViewBag.DanhSachMon = new SelectList(await _db.HocPhans.OrderBy(h => h.MaHP).ToListAsync(), "Id", "TenHP", HocPhanTienQuyetId);

                // Return a model populated from posted values so checkbox and selects keep posted state
                var vm = new HocPhanTienQuyet
                {
                    Id = Id,
                    HocPhanId = HocPhanId,
                    HocPhanTienQuyetId = HocPhanTienQuyetId,
                    IsBatBuoc = IsBatBuoc
                };
                return View(vm);
            }

            tq.HocPhanId = HocPhanId;
            tq.HocPhanTienQuyetId = HocPhanTienQuyetId;
            tq.IsBatBuoc = IsBatBuoc;

            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật tiền quyết thành công!";
            return RedirectToAction("DanhSachTienQuyet");
        }

        [HttpPost]
        public async Task<IActionResult> XoaTienQuyet(int id)
        {
            if (!KiemTraAdmin()) return Json(new { ok = false });
            var tq = await _db.HocPhanTienQuyets.FindAsync(id);
            if (tq == null) return Json(new { ok = false });
            _db.HocPhanTienQuyets.Remove(tq);
            await _db.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // GET: /Admin/SuaSinhVien
        public async Task<IActionResult> SuaSinhVien(string id)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            var sv = await _db.Users
                .Include(u => u.Khoa)
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == "SinhVien");

            if (sv == null) return NotFound();

            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa", sv.KhoaId);
            return View(sv);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaSinhVien(string Id, string MaSV, string HoTen, string Email,
            string SoDienThoai, string LopHanhChinh, int? KhoaId, string MatKhauMoi)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            var sv = await _db.Users.FindAsync(Id);
            if (sv == null) return NotFound();

            bool hasError = false;

            if (string.IsNullOrWhiteSpace(HoTen))
            {
                ModelState.AddModelError("HoTen", "Họ tên không được để trống");
                hasError = true;
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                ModelState.AddModelError("Email", "Email không được để trống");
                hasError = true;
            }
            else if (await _db.Users.AnyAsync(u => u.Email == Email && u.Id != Id))
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng");
                hasError = true;
            }

            if (string.IsNullOrWhiteSpace(SoDienThoai))
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại không được để trống");
                hasError = true;
            }

            // Ensure MaSV is not changed from the UI (view shows it readonly)
            if (!string.Equals(sv.MaSV ?? string.Empty, MaSV ?? string.Empty, StringComparison.Ordinal))
            {
                ModelState.AddModelError("MaSV", "Mã sinh viên không thể thay đổi");
                hasError = true;
            }

            if (hasError)
            {
                ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa", KhoaId);
                return View(sv);
            }

            sv.HoTen = HoTen;
            sv.Email = Email;
            sv.SoDienThoai = SoDienThoai;
            sv.LopHanhChinh = LopHanhChinh;
            sv.KhoaId = KhoaId;

            if (!string.IsNullOrWhiteSpace(MatKhauMoi))
            {
                sv.PasswordHash = MatKhauHelper.MaHoa(MatKhauMoi);
            }

            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Cập nhật sinh viên thành công!";
            return RedirectToAction("DanhSachSinhVien");
        }

        // GET: /Admin/ThemSinhVien
        public async Task<IActionResult> ThemSinhVien()
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");
            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemSinhVien(string MaSV, string HoTen, string Email,
            string SoDienThoai, string LopHanhChinh, int? KhoaId, string MatKhau)
        {
            if (!KiemTraAdmin()) return RedirectToAction("DangNhap", "Account");

            bool hasError = false;
            if (string.IsNullOrWhiteSpace(MaSV))
            { ModelState.AddModelError("MaSV", "Mã sinh viên không được để trống"); hasError = true; }
            else if (await _db.Users.AnyAsync(u => u.MaSV == MaSV))
            { ModelState.AddModelError("MaSV", "Mã sinh viên đã tồn tại"); hasError = true; }

            if (string.IsNullOrWhiteSpace(HoTen))
            { ModelState.AddModelError("HoTen", "Họ tên không được để trống"); hasError = true; }

            if (string.IsNullOrWhiteSpace(Email))
            { ModelState.AddModelError("Email", "Email không được để trống"); hasError = true; }
            else if (await _db.Users.AnyAsync(u => u.Email == Email))
            { ModelState.AddModelError("Email", "Email đã được sử dụng"); hasError = true; }

            if (string.IsNullOrWhiteSpace(SoDienThoai))
            { ModelState.AddModelError("SoDienThoai", "Số điện thoại không được để trống"); hasError = true; }

            if (hasError)
            {
                ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
                ViewBag.MaSV = MaSV; ViewBag.HoTen = HoTen; ViewBag.Email = Email;
                ViewBag.SoDienThoai = SoDienThoai; ViewBag.LopHanhChinh = LopHanhChinh;
                ViewBag.KhoaId = KhoaId;
                return View();
            }

            var user = new Users
            {
                Id = Guid.NewGuid().ToString(),
                MaSV = MaSV,
                MaAdmin = null,
                HoTen = HoTen,
                Email = Email,
                SoDienThoai = SoDienThoai,
                LopHanhChinh = LopHanhChinh,
                KhoaId = KhoaId,
                Role = "SinhVien",
                PasswordHash = MatKhauHelper.MaHoa(string.IsNullOrWhiteSpace(MatKhau) ? "SinhVien@123" : MatKhau),
                NgayTao = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = "Thêm sinh viên thành công!";
            return RedirectToAction("DanhSachSinhVien");
        }
    }
}

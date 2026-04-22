// Controllers/AccountController.cs
using BTLWNC.Data;
using BTLWNC.Helpers;
using BTLWNC.Models;
using BTLWNC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace BTLWNC.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;

        public AccountController(AppDbContext db)
        {
            _db = db;
        }

        // ====================================================
        // GET: /Account/DangNhap
        // ====================================================
        [HttpGet]
        public IActionResult DangNhap(string returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                return role == "Admin"
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("TrangChu", "SinhVien");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View(new DangNhapViewModel());
        }

        // ====================================================
        // POST: /Account/DangNhap
        // ====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(DangNhapViewModel model, string returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            Users user = null;

            if (model.LoaiTaiKhoan == "SinhVien")
            {
                // Tìm theo MaSV, Role phải là SinhVien
                user = await _db.Users
                    .Include(u => u.Khoa)
                    .FirstOrDefaultAsync(u => u.MaSV == model.MaDangNhap && u.Role == "SinhVien");

                if (user == null || !MatKhauHelper.KiemTra(model.MatKhau, user.PasswordHash))
                {
                    ModelState.AddModelError("", "Mã sinh viên hoặc mật khẩu không đúng.");
                    return View(model);
                }
            }
            else // Admin
            {
                // Tìm theo MaAdmin, Role phải là Admin
                user = await _db.Users
                    .Include(u => u.Khoa)
                    .FirstOrDefaultAsync(u => u.MaAdmin == model.MaDangNhap && u.Role == "Admin");

                if (user == null || !MatKhauHelper.KiemTra(model.MatKhau, user.PasswordHash))
                {
                    ModelState.AddModelError("", "Mã quản trị viên hoặc mật khẩu không đúng.");
                    return View(model);
                }
            }

            // Tạo claims và sign-in bằng cookie
            var claims = new[]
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

            // Tăng số lần truy cập
            user.SoLanTruyCap++;
            user.LanTruyCapCuoi = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return user.Role == "Admin"
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("TrangChu", "SinhVien");
        }

        // ====================================================
        // GET: /Account/DangKy  (chỉ dành cho sinh viên)
        // ====================================================
        [HttpGet]
        public async Task<IActionResult> DangKy()
        {
            ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
            return View();
        }

        // ====================================================
        // POST: /Account/DangKy
        // ====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKy(DangKyTaiKhoanViewModel model)
        {
            var captchaCookie = Request.Cookies["Captcha"];
            if (model.Captcha?.ToUpper() != captchaCookie?.ToUpper())
                ModelState.AddModelError("Captcha", "Mã captcha không đúng");

            if (await _db.Users.AnyAsync(u => u.MaSV == model.MaSV))
                ModelState.AddModelError("MaSV", "Mã sinh viên này đã được đăng ký");

            if (await _db.Users.AnyAsync(u => u.Email == model.Email))
                ModelState.AddModelError("Email", "Email này đã được sử dụng");

            if (!ModelState.IsValid)
            {
                ViewBag.DanhSachKhoa = new SelectList(await _db.Khoas.ToListAsync(), "Id", "TenKhoa");
                return View(model);
            }

            var user = new Users
            {
                Id = Guid.NewGuid().ToString(),
                MaSV = model.MaSV,
                MaAdmin = null,
                HoTen = model.HoTen,
                Email = model.Email,
                SoDienThoai = model.SoDienThoai,
                LopHanhChinh = model.LopHanhChinh,
                KhoaId = model.KhoaId,
                Role = "SinhVien",
                PasswordHash = MatKhauHelper.MaHoa(model.MatKhau),
                NgayTao = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            Response.Cookies.Delete("Captcha");

            TempData["ThanhCong"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
            return RedirectToAction("DangNhap");
        }

        // ====================================================
        // GET: /Account/QuenMatKhau
        // ====================================================
        [HttpGet]
        public IActionResult QuenMatKhau()
        {
            return View(new QuenMatKhauViewModel());
        }

        // ====================================================
        // POST: /Account/QuenMatKhau
        // ====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuenMatKhau(QuenMatKhauViewModel model)
        {
            var captchaCookie = Request.Cookies["Captcha"];
            if (model.Captcha?.ToUpper() != captchaCookie?.ToUpper())
                ModelState.AddModelError("Captcha", "Mã captcha không đúng");

            if (!ModelState.IsValid) return View(model);

            Users user = null;

            if (model.LoaiTaiKhoan == "SinhVien")
            {
                user = await _db.Users.FirstOrDefaultAsync(u =>
                    u.MaSV == model.MaDangNhap &&
                    u.Email == model.Email &&
                    u.HoTen == model.HoTen &&
                    u.Role == "SinhVien");
            }
            else
            {
                user = await _db.Users.FirstOrDefaultAsync(u =>
                    u.MaAdmin == model.MaDangNhap &&
                    u.Email == model.Email &&
                    u.HoTen == model.HoTen &&
                    u.Role == "Admin");
            }

            if (user == null)
            {
                ModelState.AddModelError("", "Thông tin không chính xác. Vui lòng kiểm tra lại.");
                return View(model);
            }

            user.PasswordHash = MatKhauHelper.MaHoa(model.MatKhauMoi);
            await _db.SaveChangesAsync();

            Response.Cookies.Delete("Captcha");

            TempData["ThanhCong"] = "Tạo lại mật khẩu thành công!";
            return RedirectToAction("DangNhap");
        }

        // ====================================================
        // GET: /Account/DangXuat
        // ====================================================
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            Response.Cookies.Delete("Captcha");
            return RedirectToAction("DangNhap");
        }

        // ====================================================
        // GET: /Account/Captcha
        // ====================================================
        [HttpGet]
        public IActionResult Captcha()
        {
            var ma = CaptchaHelper.TaoMaCaptcha();

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddMinutes(5),
                Secure = Request.IsHttps
            };
            Response.Cookies.Append("Captcha", ma, cookieOptions);

            var anh = CaptchaHelper.TaoAnhCaptcha(ma);
            return File(anh, "image/png");
        }
    }
}
// Data/ApplicationDbContext.cs
using BTLWNC.Helpers;
using BTLWNC.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;

namespace BTLWNC.Data
{
    public class AppDbContext : IdentityDbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Users> Users { get; set; }
        public DbSet<Khoa> Khoas { get; set; }
        public DbSet<GiangVien> GiangViens { get; set; }
        public DbSet<HocKy> HocKys { get; set; }
        public DbSet<HocPhan> HocPhans { get; set; }
        public DbSet<HocPhanTienQuyet> HocPhanTienQuyets { get; set; }
        public DbSet<LopHoc> LopHocs { get; set; }
        public DbSet<LichHoc> LichHocs { get; set; }
        public DbSet<DangKy> DangKys { get; set; }
        public DbSet<KetQuaHocTap> KetQuaHocTaps { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== Relationships =====
            modelBuilder.Entity<HocPhanTienQuyet>()
                .HasOne(h => h.HocPhan).WithMany(h => h.HocPhanTienQuyets)
                .HasForeignKey(h => h.HocPhanId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<HocPhanTienQuyet>()
                .HasOne(h => h.MonTienQuyet).WithMany()
                .HasForeignKey(h => h.HocPhanTienQuyetId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DangKy>()
                .HasOne(d => d.SinhVien).WithMany(u => u.DangKys)
                .HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DangKy>()
                .HasOne(d => d.LopHoc).WithMany(l => l.DangKys)
                .HasForeignKey(d => d.LopHocId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<KetQuaHocTap>()
                .HasOne(k => k.SinhVien).WithMany(u => u.KetQuaHocTaps)
                .HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<KetQuaHocTap>()
                .HasOne(k => k.HocPhan).WithMany(h => h.KetQuaHocTaps)
                .HasForeignKey(k => k.HocPhanId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LopHoc>()
                .HasOne(l => l.HocPhan).WithMany(h => h.LopHocs)
                .HasForeignKey(l => l.HocPhanId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LopHoc>()
                .HasOne(l => l.GiangVien).WithMany(g => g.LopHocs)
                .HasForeignKey(l => l.GiangVienId).OnDelete(DeleteBehavior.Restrict);

            // ===== Unique Indexes =====
            // MaSV unique chỉ áp dụng khi không null (lọc null)
            modelBuilder.Entity<Users>()
                .HasIndex(u => u.MaSV)
                .IsUnique()
                .HasFilter("[MaSV] IS NOT NULL");

            // MaAdmin unique chỉ khi không null
            modelBuilder.Entity<Users>()
                .HasIndex(u => u.MaAdmin)
                .IsUnique()
                .HasFilter("[MaAdmin] IS NOT NULL");

            modelBuilder.Entity<Users>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Khoa>()
                .HasIndex(k => k.MaKhoa).IsUnique();

            modelBuilder.Entity<GiangVien>()
                .HasIndex(g => g.MaGV).IsUnique();

            modelBuilder.Entity<HocPhan>()
                .HasIndex(h => h.MaHP).IsUnique();

            modelBuilder.Entity<LopHoc>()
                .HasIndex(l => l.MaLop).IsUnique();

            modelBuilder.Entity<HocKy>()
                .HasIndex(h => h.MaHocKy).IsUnique();

            // Make unique index apply only for active registrations.
            // This allows a student to re-register after a previous registration was cancelled
            // because cancelled rows (TrangThai != 'Đã đăng ký') will not be included in the unique index.
            modelBuilder.Entity<DangKy>()
                .HasIndex(d => new { d.UserId, d.LopHocId })
                .IsUnique()
                .HasFilter("[TrangThai] = 'Đã đăng ký'");

            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Khoa>().HasData(
                new Khoa { Id = 1, MaKhoa = "CNTT", TenKhoa = "Công nghệ Thông tin", MoTa = "Khoa Công nghệ Thông tin" },
                new Khoa { Id = 2, MaKhoa = "KTPM", TenKhoa = "Kỹ thuật Phần mềm", MoTa = "Khoa Kỹ thuật Phần mềm" },
                new Khoa { Id = 3, MaKhoa = "HTTT", TenKhoa = "Hệ thống Thông tin", MoTa = "Khoa Hệ thống Thông tin" }
            );

            modelBuilder.Entity<HocKy>().HasData(new HocKy
            {
                Id = 1,
                MaHocKy = "HK20251",
                TenHocKy = "Học kỳ 1 năm 2025",
                NgayBatDau = new DateTime(2025, 9, 1),
                NgayKetThuc = new DateTime(2026, 1, 15),
                SoTinChiToiThieu = 12,
                SoTinChiToiDa = 25,
                DangHoatDong = true
            });

            // Admin mặc định:
            // - MaSV = null  (Admin không có mã sinh viên)
            // - MaAdmin = "QTV001"  (đây là mã dùng để đăng nhập)
            // - Mật khẩu: Admin@123456
            modelBuilder.Entity<Users>().HasData(new Users
            {
                Id = "admin-001",
                MaSV = null,
                MaAdmin = "QTV001",
                HoTen = "Quản trị viên",
                Email = "admin@university.edu.vn",
                SoDienThoai = "0123456789",
                LopHanhChinh = null,
                KhoaId = null,
                Role = "Admin",
                PasswordHash = MatKhauHelper.MaHoa("Admin@123456"),
                NgayTao = new DateTime(2025, 1, 1)
            });
        }
    }
}
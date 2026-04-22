using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace BTLWNC.Helpers
{
    /// <summary>
    /// Helper xử lý mật khẩu - mã hóa và kiểm tra bằng Base64
    /// </summary>
    public static class MatKhauHelper
    {
        private const string Salt = "BTLWNC_SALT_2025";

        public static string MaHoa(string matKhau)
        {
            if (string.IsNullOrEmpty(matKhau)) return "";
            string combined = Salt + matKhau + Salt;
            byte[] bytes = Encoding.UTF8.GetBytes(combined);
            return Convert.ToBase64String(bytes);
        }

        public static bool KiemTra(string matKhau, string hash)
        {
            if (string.IsNullOrEmpty(matKhau) || string.IsNullOrEmpty(hash)) return false;
            return MaHoa(matKhau) == hash;
        }

        public static bool HopLe(string matKhau)
        {
            return !string.IsNullOrWhiteSpace(matKhau) && matKhau.Length >= 6;
        }
    }

    /// <summary>
    /// Helper tạo và kiểm tra mã Captcha
    /// </summary>
    public static class CaptchaHelper
    {
        private static readonly Random _random = new Random();
        private const string _kyTu = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string TaoMaCaptcha(int dooDai = 5)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < dooDai; i++)
                sb.Append(_kyTu[_random.Next(_kyTu.Length)]);
            return sb.ToString();
        }

        public static byte[] TaoAnhCaptcha(string ma)
        {
            int width = 120, height = 40;
            using var bmp = new Bitmap(width, height);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var brush = new SolidBrush(Color.FromArgb(240, 240, 255));
            g.FillRectangle(brush, 0, 0, width, height);

            for (int i = 0; i < 50; i++)
            {
                int x = _random.Next(width), y = _random.Next(height);
                g.FillRectangle(Brushes.LightGray, x, y, 1, 1);
            }

            using var font = new Font("Arial", 20, FontStyle.Bold);
            for (int i = 0; i < ma.Length; i++)
            {
                var color = Color.FromArgb(_random.Next(0, 100), _random.Next(0, 100), _random.Next(100, 200));
                using var charBrush = new SolidBrush(color);
                g.DrawString(ma[i].ToString(), font, charBrush, 18 * i + 5, _random.Next(2, 8));
            }

            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }
    }
}

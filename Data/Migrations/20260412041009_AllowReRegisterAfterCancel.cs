using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BTLWNC.Data.Migrations
{
    /// <inheritdoc />
    public partial class AllowReRegisterAfterCancel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DangKys_UserId_LopHocId",
                table: "DangKys");

            migrationBuilder.CreateIndex(
                name: "IX_DangKys_UserId_LopHocId",
                table: "DangKys",
                columns: new[] { "UserId", "LopHocId" },
                unique: true,
                filter: "[TrangThai] = 'Đã đăng ký'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DangKys_UserId_LopHocId",
                table: "DangKys");

            migrationBuilder.CreateIndex(
                name: "IX_DangKys_UserId_LopHocId",
                table: "DangKys",
                columns: new[] { "UserId", "LopHocId" },
                unique: true);
        }
    }
}

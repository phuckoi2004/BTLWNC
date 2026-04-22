using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BTLWNC.Data.Migrations
{
    /// <inheritdoc />
    public partial class ThemMaAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Thêm cột MaAdmin vào bảng Users
            migrationBuilder.AddColumn<string>(
                name: "MaAdmin",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            // Cập nhật seed admin - đặt MaAdmin cho tài khoản admin mặc định
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: "admin-001",
                columns: new[] { "MaAdmin", "PasswordHash" },
                values: new object[] { "QTV001", "QlRMV05DX1NBTFRfMjAyNUFkbWluQDEyMzQ1NkJUTFdOQ19TQUxUXzIwMjU=" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaAdmin",
                table: "Users");
        }
    }
}

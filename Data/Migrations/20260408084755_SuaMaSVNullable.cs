using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BTLWNC.Data.Migrations
{
    /// <inheritdoc />
    public partial class SuaMaSVNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_MaSV",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "SoDienThoai",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                table: "Users",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MaSV",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "LopHanhChinh",
                table: "Users",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "MaAdmin",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: "admin-001",
                columns: new[] { "LopHanhChinh", "MaAdmin", "MaSV" },
                values: new object[] { null, "QTV001", null });

            migrationBuilder.CreateIndex(
                name: "IX_Users_MaAdmin",
                table: "Users",
                column: "MaAdmin",
                unique: true,
                filter: "[MaAdmin] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Users_MaSV",
                table: "Users",
                column: "MaSV",
                unique: true,
                filter: "[MaSV] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_MaAdmin",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_MaSV",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MaAdmin",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "SoDienThoai",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MaSV",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LopHanhChinh",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: "admin-001",
                columns: new[] { "LopHanhChinh", "MaSV" },
                values: new object[] { "N/A", "ADMIN001" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_MaSV",
                table: "Users",
                column: "MaSV",
                unique: true);
        }
    }
}

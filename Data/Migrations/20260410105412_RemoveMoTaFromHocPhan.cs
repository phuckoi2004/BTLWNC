using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BTLWNC.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveMoTaFromHocPhan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Khoas_KhoaId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MoTa",
                table: "HocPhans");

            migrationBuilder.AlterColumn<string>(
                name: "MaHocPhan",
                table: "KetQuaHocTaps",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Khoas_KhoaId",
                table: "Users",
                column: "KhoaId",
                principalTable: "Khoas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Khoas_KhoaId",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "MaHocPhan",
                table: "KetQuaHocTaps",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<string>(
                name: "MoTa",
                table: "HocPhans",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Khoas_KhoaId",
                table: "Users",
                column: "KhoaId",
                principalTable: "Khoas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Social_Media.Migrations;

/// <inheritdoc />
public partial class _20261211204459_add_profile_table : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Bio",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "DateOfBirth",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Gender",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "IsPrivate",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "ProfileImageUrl",
            table: "AspNetUsers");

        migrationBuilder.CreateTable(
            name: "Profiles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Bio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ProfileImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Gender = table.Column<int>(type: "int", nullable: false),
                DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsPrivate = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Profiles", x => x.UserId);
                table.ForeignKey(
                    name: "FK_Profiles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Profiles");

        migrationBuilder.AddColumn<string>(
            name: "Bio",
            table: "AspNetUsers",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "DateOfBirth",
            table: "AspNetUsers",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

        migrationBuilder.AddColumn<int>(
            name: "Gender",
            table: "AspNetUsers",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "IsPrivate",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "ProfileImageUrl",
            table: "AspNetUsers",
            type: "nvarchar(max)",
            nullable: true);
    }
}

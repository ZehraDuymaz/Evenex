using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evenex.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizerOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // EF'nin ürettiği hali mevcut kayıtlara OrganizerId = 0 yazıyordu; 0 numaralı kullanıcı olmadığı için
            // foreign key hata verirdi. O yüzden 3 adımda yapıyoruz:
            //   1) kolonu boş geçilebilir ekle  2) eski kayıtların sahibini bul  3) kolonu zorunlu yap
            migrationBuilder.AddColumn<int>(
                name: "OrganizerId",
                table: "Venues",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrganizerId",
                table: "Events",
                type: "int",
                nullable: true);

            // Sahip = kaydı oluşturan kullanıcı (CreatedUser'daki email). O kullanıcı artık yoksa ilk Admin (Role = 2).
            foreach (var table in new[] { "Venues", "Events" })
            {
                migrationBuilder.Sql($"""
                    UPDATE t SET OrganizerId = COALESCE(
                        (SELECT TOP 1 u.Id FROM Users u WHERE u.Email = t.CreatedUser ORDER BY u.IsDeleted, u.Id),
                        (SELECT TOP 1 u.Id FROM Users u WHERE u.Role = 2 AND u.IsDeleted = 0 ORDER BY u.Id))
                    FROM {table} t;
                    """);

                migrationBuilder.AlterColumn<int>(
                    name: "OrganizerId",
                    table: table,
                    type: "int",
                    nullable: false,
                    oldClrType: typeof(int),
                    oldType: "int",
                    oldNullable: true);
            }

            migrationBuilder.CreateIndex(
                name: "IX_Venues_OrganizerId",
                table: "Venues",
                column: "OrganizerId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_OrganizerId",
                table: "Events",
                column: "OrganizerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Users_OrganizerId",
                table: "Events",
                column: "OrganizerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Venues_Users_OrganizerId",
                table: "Venues",
                column: "OrganizerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Events_Users_OrganizerId",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_Venues_Users_OrganizerId",
                table: "Venues");

            migrationBuilder.DropIndex(
                name: "IX_Venues_OrganizerId",
                table: "Venues");

            migrationBuilder.DropIndex(
                name: "IX_Events_OrganizerId",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "OrganizerId",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "OrganizerId",
                table: "Events");
        }
    }
}

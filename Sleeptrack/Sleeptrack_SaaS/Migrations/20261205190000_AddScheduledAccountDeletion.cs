using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Sleeptrack_SaaS.Data;

namespace Sleeptrack_SaaS.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261205190000_AddScheduledAccountDeletion")]
public partial class AddScheduledAccountDeletion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Name", table: "AspNetUsers", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "DeletionScheduledAtUtc", table: "AspNetUsers", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<bool>(name: "DeletionWasLocked", table: "AspNetUsers", type: "bit", nullable: false, defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Name", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "DeletionScheduledAtUtc", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "DeletionWasLocked", table: "AspNetUsers");
    }
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Sleeptrack_SaaS.Data;

namespace Sleeptrack_SaaS.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261205203000_RemoveOptionalDisplayName")]
public partial class RemoveOptionalDisplayName : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Name", table: "AspNetUsers");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Name", table: "AspNetUsers", type: "nvarchar(100)", maxLength: 100, nullable: true);
    }
}

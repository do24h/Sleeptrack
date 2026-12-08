using Microsoft.EntityFrameworkCore.Migrations;

namespace Sleeptrack_SaaS.Migrations.PostgreSql;

public partial class StoreSleepWallClockTimes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "SleepEntries"
                ALTER COLUMN "Bedtime" TYPE timestamp without time zone USING "Bedtime" AT TIME ZONE 'UTC',
                ALTER COLUMN "WakeTime" TYPE timestamp without time zone USING "WakeTime" AT TIME ZONE 'UTC';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "SleepEntries"
                ALTER COLUMN "Bedtime" TYPE timestamp with time zone USING "Bedtime" AT TIME ZONE 'UTC',
                ALTER COLUMN "WakeTime" TYPE timestamp with time zone USING "WakeTime" AT TIME ZONE 'UTC';
            """);
    }
}

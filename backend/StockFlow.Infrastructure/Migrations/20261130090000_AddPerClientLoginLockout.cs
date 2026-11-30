using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace StockFlow.Infrastructure.Migrations;

/// <summary>
/// Per-client (user + IP) failed-login counters. Accessed only through raw SQL in
/// UserRepository, so the table is intentionally not part of the EF model.
/// </summary>
[DbContext(typeof(StockFlowDbContext))]
[Migration("20261130090000_AddPerClientLoginLockout")]
public sealed class AddPerClientLoginLockout : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE identity.login_failures (
                user_id uuid NOT NULL REFERENCES identity.users (id) ON DELETE CASCADE,
                client_key character varying(64) NOT NULL,
                failed_attempts integer NOT NULL CHECK (failed_attempts >= 0),
                lockout_end timestamp with time zone NULL,
                updated_at timestamp with time zone NOT NULL,
                CONSTRAINT "PK_login_failures" PRIMARY KEY (user_id, client_key)
            );
            CREATE INDEX "IX_login_failures_updated_at" ON identity.login_failures (updated_at);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS identity.login_failures;");
    }
}

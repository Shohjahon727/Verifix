using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Verifix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixEmployeePayTypeDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE employees
                SET "PayType" = 'Fixed'
                WHERE "PayType" IS NULL OR "PayType" = '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

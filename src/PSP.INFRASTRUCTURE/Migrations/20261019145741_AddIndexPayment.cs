using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PSP.INFRASTRUCTURE.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payments_merchant_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payments_merchant_order_id",
                table: "payments");

            migrationBuilder.CreateIndex(
                name: "ix_payments_merchant_id_merchant_order_id",
                table: "payments",
                columns: new[] { "merchant_id", "merchant_order_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payments_merchant_id_merchant_order_id",
                table: "payments");

            migrationBuilder.CreateIndex(
                name: "ix_payments_merchant_id",
                table: "payments",
                column: "merchant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_merchant_order_id",
                table: "payments",
                column: "merchant_order_id");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taklifnoma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRsvpEditTokenHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "edit_token_hash",
                table: "rsvps",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_rsvps_edit_token_hash",
                table: "rsvps",
                column: "edit_token_hash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_rsvps_edit_token_hash",
                table: "rsvps");

            migrationBuilder.DropColumn(
                name: "edit_token_hash",
                table: "rsvps");
        }
    }
}

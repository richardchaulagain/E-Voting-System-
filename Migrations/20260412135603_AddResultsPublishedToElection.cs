using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Voting.Migrations
{
    /// <inheritdoc />
    public partial class AddResultsPublishedToElection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ResultsPublished",
                table: "Elections",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResultsPublished",
                table: "Elections");
        }
    }
}

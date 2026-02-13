using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Voting.Migrations
{
    /// <inheritdoc />
    public partial class AddElectionScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CandidateRegistrationEndDate",
                table: "Elections",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CandidateRegistrationStartDate",
                table: "Elections",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VotingEndDate",
                table: "Elections",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VotingStartDate",
                table: "Elections",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CandidateRegistrationEndDate",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "CandidateRegistrationStartDate",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "VotingEndDate",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "VotingStartDate",
                table: "Elections");
        }
    }
}

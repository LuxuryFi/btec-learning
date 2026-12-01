using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalAccessibilityResearch1.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTaskAttemptColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CorrectCount",
                table: "TaskAttempts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DurationSeconds",
                table: "TaskAttempts",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EaseOfUseRating",
                table: "TaskAttempts",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LessonId",
                table: "TaskAttempts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Score",
                table: "TaskAttempts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "StudentFeedback",
                table: "TaskAttempts",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalQuestions",
                table: "TaskAttempts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CorrectCount",
                table: "TaskAttempts");

            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "TaskAttempts");

            migrationBuilder.DropColumn(
                name: "EaseOfUseRating",
                table: "TaskAttempts");

            migrationBuilder.DropColumn(
                name: "LessonId",
                table: "TaskAttempts");

            migrationBuilder.DropColumn(
                name: "Score",
                table: "TaskAttempts");

            migrationBuilder.DropColumn(
                name: "StudentFeedback",
                table: "TaskAttempts");

            migrationBuilder.DropColumn(
                name: "TotalQuestions",
                table: "TaskAttempts");
        }
    }
}

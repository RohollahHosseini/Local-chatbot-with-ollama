using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace LocalChatbot.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixDocumentChunkConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Vector>(
                name: "Embedding",
                table: "DocumentChunks",
                type: "vector(768)",
                nullable: false,
                oldClrType: typeof(Vector),
                oldType: "vector");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentChunks_DocumentId_PageNumber_ChunkIndex",
                table: "DocumentChunks",
                columns: new[] { "DocumentId", "PageNumber", "ChunkIndex" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentChunks_Documents_DocumentId",
                table: "DocumentChunks",
                column: "DocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentChunks_Documents_DocumentId",
                table: "DocumentChunks");

            migrationBuilder.DropIndex(
                name: "IX_DocumentChunks_DocumentId_PageNumber_ChunkIndex",
                table: "DocumentChunks");

            migrationBuilder.AlterColumn<Vector>(
                name: "Embedding",
                table: "DocumentChunks",
                type: "vector",
                nullable: false,
                oldClrType: typeof(Vector),
                oldType: "vector(768)");
        }
    }
}

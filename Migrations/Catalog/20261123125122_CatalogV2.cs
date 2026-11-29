using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ASPCoreFirstApp.Migrations.Catalog
{
    /// <inheritdoc />
    public partial class CatalogV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[dbo].[Movies]', N'U') IS NOT NULL
                BEGIN
                    ALTER TABLE [dbo].[Movies] DROP CONSTRAINT IF EXISTS [FK_Movies_Genres_GenreId];

                    SELECT [Id], [Name], [GenreId], [IsAvailable], [ImageUrl]
                    INTO [#CatalogMovies]
                    FROM [dbo].[Movies];

                    DROP TABLE [dbo].[Movies];
                END;

                DROP TABLE IF EXISTS [dbo].[Genres];

                CREATE TABLE [dbo].[Genres]
                (
                    [Id] uniqueidentifier NOT NULL,
                    [Name] nvarchar(100) NOT NULL,
                    CONSTRAINT [PK_Genres] PRIMARY KEY ([Id])
                );

                CREATE TABLE [dbo].[Movies]
                (
                    [Id] int NOT NULL IDENTITY(1,1),
                    [Name] nvarchar(100) NOT NULL,
                    [GenreId] uniqueidentifier NOT NULL,
                    [IsAvailable] bit NOT NULL DEFAULT CAST(1 AS bit),
                    [ImageUrl] nvarchar(max) NULL,
                    [RowVersion] rowversion NULL,
                    CONSTRAINT [PK_Movies] PRIMARY KEY ([Id])
                );

                INSERT [dbo].[Genres] ([Id], [Name]) VALUES
                    ('84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 'Action'),
                    ('79e6f638-d7e7-4f63-8365-f172cb925381', 'Drame'),
                    ('3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 'Science-fiction');

                IF OBJECT_ID(N'tempdb..[#CatalogMovies]', N'U') IS NOT NULL
                BEGIN
                    SET IDENTITY_INSERT [dbo].[Movies] ON;

                    INSERT [dbo].[Movies] ([Id], [Name], [GenreId], [IsAvailable], [ImageUrl])
                    SELECT m.[Id], m.[Name],
                        CASE m.[GenreId]
                            WHEN 1 THEN '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285'
                            WHEN 2 THEN '79e6f638-d7e7-4f63-8365-f172cb925381'
                            ELSE '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c'
                        END,
                        m.[IsAvailable], m.[ImageUrl]
                    FROM [#CatalogMovies] m;

                    SET IDENTITY_INSERT [dbo].[Movies] OFF;
                    DROP TABLE [#CatalogMovies];
                END;

                IF NOT EXISTS (SELECT 1 FROM [dbo].[Movies])
                BEGIN
                    SET IDENTITY_INSERT [dbo].[Movies] ON;
                    INSERT [dbo].[Movies] ([Id], [Name], [GenreId], [IsAvailable])
                    VALUES
                        (1, 'Inception', '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1),
                        (2, 'Gladiator', '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 1),
                        (3, 'Interstellar', '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1);
                    SET IDENTITY_INSERT [dbo].[Movies] OFF;
                END;

                ALTER TABLE [dbo].[Movies]
                    ADD CONSTRAINT [FK_Movies_Genres_GenreId]
                    FOREIGN KEY ([GenreId]) REFERENCES [dbo].[Genres] ([Id])
                    ON DELETE NO ACTION;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies");

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: new Guid("79e6f638-d7e7-4f63-8365-f172cb925381"));

            migrationBuilder.DeleteData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"));

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: new Guid("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"));

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Movies");

            migrationBuilder.AlterColumn<int>(
                name: "GenreId",
                table: "Movies",
                type: "int",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "Genres",
                type: "int",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier")
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.InsertData(
                table: "Genres",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Action" },
                    { 2, "Drame" },
                    { 3, "Comédie" }
                });

            migrationBuilder.AddForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies",
                column: "GenreId",
                principalTable: "Genres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

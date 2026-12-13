using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripPlanner.Migrations
{
    /// <inheritdoc />
    public partial class AddDomainEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ContActiv",
                table: "AspNetUsers",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Discriminator",
                table: "AspNetUsers",
                type: "nvarchar(13)",
                maxLength: 13,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Nume",
                table: "AspNetUsers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Calatorii",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Titlu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Destinatie = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descriere = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DataInceput = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataSfarsit = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AutorId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UrlMedia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Media = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Calatorii", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Calatorii_AspNetUsers_AutorId",
                        column: x => x.AutorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Activitati",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Titlu = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descriere = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DataActivitate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CalatorieId = table.Column<int>(type: "int", nullable: false),
                    UtilizatorAtribuitId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activitati", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Activitati_AspNetUsers_UtilizatorAtribuitId",
                        column: x => x.UtilizatorAtribuitId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Activitati_Calatorii_CalatorieId",
                        column: x => x.CalatorieId,
                        principalTable: "Calatorii",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ParticipantiCalatorii",
                columns: table => new
                {
                    CalatorieId = table.Column<int>(type: "int", nullable: false),
                    UtilizatorId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParticipantiCalatorii", x => new { x.CalatorieId, x.UtilizatorId });
                    table.ForeignKey(
                        name: "FK_ParticipantiCalatorii_AspNetUsers_UtilizatorId",
                        column: x => x.UtilizatorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParticipantiCalatorii_Calatorii_CalatorieId",
                        column: x => x.CalatorieId,
                        principalTable: "Calatorii",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Comentarii",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ActivitateId = table.Column<int>(type: "int", nullable: false),
                    AutorId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comentarii", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Comentarii_Activitati_ActivitateId",
                        column: x => x.ActivitateId,
                        principalTable: "Activitati",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Comentarii_AspNetUsers_AutorId",
                        column: x => x.AutorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Activitati_CalatorieId",
                table: "Activitati",
                column: "CalatorieId");

            migrationBuilder.CreateIndex(
                name: "IX_Activitati_UtilizatorAtribuitId",
                table: "Activitati",
                column: "UtilizatorAtribuitId");

            migrationBuilder.CreateIndex(
                name: "IX_Calatorii_AutorId",
                table: "Calatorii",
                column: "AutorId");

            migrationBuilder.CreateIndex(
                name: "IX_Comentarii_ActivitateId",
                table: "Comentarii",
                column: "ActivitateId");

            migrationBuilder.CreateIndex(
                name: "IX_Comentarii_AutorId",
                table: "Comentarii",
                column: "AutorId");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantiCalatorii_UtilizatorId",
                table: "ParticipantiCalatorii",
                column: "UtilizatorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Comentarii");

            migrationBuilder.DropTable(
                name: "ParticipantiCalatorii");

            migrationBuilder.DropTable(
                name: "Activitati");

            migrationBuilder.DropTable(
                name: "Calatorii");

            migrationBuilder.DropColumn(
                name: "ContActiv",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Discriminator",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Nume",
                table: "AspNetUsers");
        }
    }
}

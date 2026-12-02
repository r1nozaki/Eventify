using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EventApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class EventOperationsAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ParticipantRegistrations_Events_EventId",
                table: "ParticipantRegistrations");

            migrationBuilder.DropForeignKey(
                name: "FK_ParticipantRegistrations_Users_UserId",
                table: "ParticipantRegistrations");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ParticipantRegistrations",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "Events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeetingUrl",
                table: "Events",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizerId",
                table: "Events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VenueId",
                table: "Events",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Attendances",
                columns: table => new
                {
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckedInAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CheckedInBy = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attendances", x => x.RegistrationId);
                    table.ForeignKey(
                        name: "FK_Attendances_ParticipantRegistrations_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "ParticipantRegistrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Attendances_Users_CheckedInBy",
                        column: x => x.CheckedInBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventCategories",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventCategories", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "RegistrationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousStatus = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsBaseline = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrationStatusHistory_ParticipantRegistrations_Registra~",
                        column: x => x.RegistrationId,
                        principalTable: "ParticipantRegistrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Venues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Venues", x => x.Id);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Registrations_Status",
                table: "ParticipantRegistrations",
                sql: "\"Status\" BETWEEN 0 AND 3");

            migrationBuilder.CreateIndex(
                name: "IX_Events_Category",
                table: "Events",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Events_OrganizerId",
                table: "Events",
                column: "OrganizerId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_VenueId",
                table: "Events",
                column: "VenueId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_Capacity",
                table: "Events",
                sql: "\"Capacity\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Events_Format",
                table: "Events",
                sql: "\"Format\" IN ('online','offline','hybrid')");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_CheckedInBy",
                table: "Attendances",
                column: "CheckedInBy");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationStatusHistory_RegistrationId_ChangedAt_Id",
                table: "RegistrationStatusHistory",
                columns: new[] { "RegistrationId", "ChangedAt", "Id" });

            migrationBuilder.Sql("""
                INSERT INTO "EventCategories" ("Code", "Name") VALUES
                    ('conference','Конференція'),('meetup','Зустріч'),('workshop','Майстер-клас'),
                    ('webinar','Вебінар'),('hackathon','Хакатон');
                INSERT INTO "EventCategories" ("Code", "Name")
                    SELECT DISTINCT "Category", "Category" FROM "Events" ON CONFLICT DO NOTHING;
                UPDATE "ParticipantRegistrations" SET "UpdatedAt" = "CreatedAt";
                INSERT INTO "RegistrationStatusHistory" ("RegistrationId","PreviousStatus","Status","ChangedAt","IsBaseline")
                    SELECT "Id",NULL,"Status",clock_timestamp(),true FROM "ParticipantRegistrations";
                CREATE FUNCTION record_registration_status() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP = 'INSERT' OR NEW."Status" IS DISTINCT FROM OLD."Status" THEN
                        INSERT INTO "RegistrationStatusHistory" ("RegistrationId","PreviousStatus","Status","ChangedAt","IsBaseline")
                        VALUES (NEW."Id",CASE WHEN TG_OP='INSERT' THEN NULL ELSE OLD."Status" END,
                                NEW."Status",clock_timestamp(),false);
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER registration_status_history AFTER INSERT OR UPDATE OF "Status"
                    ON "ParticipantRegistrations" FOR EACH ROW EXECUTE FUNCTION record_registration_status();
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_Events_EventCategories_Category",
                table: "Events",
                column: "Category",
                principalTable: "EventCategories",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Users_OrganizerId",
                table: "Events",
                column: "OrganizerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Venues_VenueId",
                table: "Events",
                column: "VenueId",
                principalTable: "Venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ParticipantRegistrations_Events_EventId",
                table: "ParticipantRegistrations",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ParticipantRegistrations_Users_UserId",
                table: "ParticipantRegistrations",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER registration_status_history ON "ParticipantRegistrations";
                DROP FUNCTION record_registration_status();
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_Events_EventCategories_Category",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_Events_Users_OrganizerId",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_Events_Venues_VenueId",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_ParticipantRegistrations_Events_EventId",
                table: "ParticipantRegistrations");

            migrationBuilder.DropForeignKey(
                name: "FK_ParticipantRegistrations_Users_UserId",
                table: "ParticipantRegistrations");

            migrationBuilder.DropTable(
                name: "Attendances");

            migrationBuilder.DropTable(
                name: "EventCategories");

            migrationBuilder.DropTable(
                name: "RegistrationStatusHistory");

            migrationBuilder.DropTable(
                name: "Venues");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Registrations_Status",
                table: "ParticipantRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_Events_Category",
                table: "Events");

            migrationBuilder.DropIndex(
                name: "IX_Events_OrganizerId",
                table: "Events");

            migrationBuilder.DropIndex(
                name: "IX_Events_VenueId",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_Capacity",
                table: "Events");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Events_Format",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ParticipantRegistrations");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "MeetingUrl",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "OrganizerId",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "VenueId",
                table: "Events");

            migrationBuilder.AddForeignKey(
                name: "FK_ParticipantRegistrations_Events_EventId",
                table: "ParticipantRegistrations",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ParticipantRegistrations_Users_UserId",
                table: "ParticipantRegistrations",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

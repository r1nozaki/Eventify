CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE TABLE "Events" (
        "Id" uuid NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(2000) NOT NULL,
        "Date" timestamp with time zone NOT NULL,
        "Location" character varying(300) NOT NULL,
        "Capacity" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Events" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "Username" character varying(100) NOT NULL,
        "Email" character varying(255) NOT NULL,
        "PasswordHash" text NOT NULL,
        "Role" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE TABLE "ParticipantRegistrations" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "EventId" uuid NOT NULL,
        "Status" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_ParticipantRegistrations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ParticipantRegistrations_Events_EventId" FOREIGN KEY ("EventId") REFERENCES "Events" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ParticipantRegistrations_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE INDEX "IX_ParticipantRegistrations_EventId" ON "ParticipantRegistrations" ("EventId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_ParticipantRegistrations_UserId_EventId" ON "ParticipantRegistrations" ("UserId", "EventId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Users_Username" ON "Users" ("Username");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508201408_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260508201408_InitialCreate', '8.0.8');
    END IF;
END $EF$;
COMMIT;
START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508202937_AddRefreshTokens') THEN
    CREATE TABLE "RefreshTokens" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "TokenHash" character varying(128) NOT NULL,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "RevokedAt" timestamp with time zone,
        CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RefreshTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508202937_AddRefreshTokens') THEN
    CREATE UNIQUE INDEX "IX_RefreshTokens_TokenHash" ON "RefreshTokens" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508202937_AddRefreshTokens') THEN
    CREATE INDEX "IX_RefreshTokens_UserId" ON "RefreshTokens" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260508202937_AddRefreshTokens') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260508202937_AddRefreshTokens', '8.0.8');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260511220256_AddEventCategoryAndFormat') THEN
    ALTER TABLE "Events" ADD "Category" character varying(50) NOT NULL DEFAULT 'meetup';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260511220256_AddEventCategoryAndFormat') THEN
    ALTER TABLE "Events" ADD "Format" character varying(32) NOT NULL DEFAULT 'offline';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260511220256_AddEventCategoryAndFormat') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260511220256_AddEventCategoryAndFormat', '8.0.8');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "ParticipantRegistrations" DROP CONSTRAINT "FK_ParticipantRegistrations_Events_EventId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "ParticipantRegistrations" DROP CONSTRAINT "FK_ParticipantRegistrations_Users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "ParticipantRegistrations" ADD "UpdatedAt" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD "ArchivedAt" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD "MeetingUrl" character varying(2000);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD "OrganizerId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD "VenueId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE TABLE "Attendances" (
        "RegistrationId" uuid NOT NULL,
        "CheckedInAt" timestamp with time zone NOT NULL,
        "CheckedInBy" uuid NOT NULL,
        CONSTRAINT "PK_Attendances" PRIMARY KEY ("RegistrationId"),
        CONSTRAINT "FK_Attendances_ParticipantRegistrations_RegistrationId" FOREIGN KEY ("RegistrationId") REFERENCES "ParticipantRegistrations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Attendances_Users_CheckedInBy" FOREIGN KEY ("CheckedInBy") REFERENCES "Users" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE TABLE "EventCategories" (
        "Code" character varying(50) NOT NULL,
        "Name" character varying(100) NOT NULL,
        CONSTRAINT "PK_EventCategories" PRIMARY KEY ("Code")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE TABLE "RegistrationStatusHistory" (
        "Id" bigint GENERATED BY DEFAULT AS IDENTITY,
        "RegistrationId" uuid NOT NULL,
        "PreviousStatus" integer,
        "Status" integer NOT NULL,
        "ChangedAt" timestamp with time zone NOT NULL,
        "IsBaseline" boolean NOT NULL,
        CONSTRAINT "PK_RegistrationStatusHistory" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RegistrationStatusHistory_ParticipantRegistrations_Registra~" FOREIGN KEY ("RegistrationId") REFERENCES "ParticipantRegistrations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE TABLE "Venues" (
        "Id" uuid NOT NULL,
        "Name" character varying(300) NOT NULL,
        "Address" character varying(500) NOT NULL,
        "City" character varying(100) NOT NULL,
        CONSTRAINT "PK_Venues" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "ParticipantRegistrations" ADD CONSTRAINT "CK_Registrations_Status" CHECK ("Status" BETWEEN 0 AND 3);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE INDEX "IX_Events_Category" ON "Events" ("Category");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE INDEX "IX_Events_OrganizerId" ON "Events" ("OrganizerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE INDEX "IX_Events_VenueId" ON "Events" ("VenueId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD CONSTRAINT "CK_Events_Capacity" CHECK ("Capacity" > 0);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD CONSTRAINT "CK_Events_Format" CHECK ("Format" IN ('online','offline','hybrid'));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE INDEX "IX_Attendances_CheckedInBy" ON "Attendances" ("CheckedInBy");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    CREATE INDEX "IX_RegistrationStatusHistory_RegistrationId_ChangedAt_Id" ON "RegistrationStatusHistory" ("RegistrationId", "ChangedAt", "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD CONSTRAINT "FK_Events_EventCategories_Category" FOREIGN KEY ("Category") REFERENCES "EventCategories" ("Code") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD CONSTRAINT "FK_Events_Users_OrganizerId" FOREIGN KEY ("OrganizerId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "Events" ADD CONSTRAINT "FK_Events_Venues_VenueId" FOREIGN KEY ("VenueId") REFERENCES "Venues" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "ParticipantRegistrations" ADD CONSTRAINT "FK_ParticipantRegistrations_Events_EventId" FOREIGN KEY ("EventId") REFERENCES "Events" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    ALTER TABLE "ParticipantRegistrations" ADD CONSTRAINT "FK_ParticipantRegistrations_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261108122559_EventOperationsAndHistory') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261108122559_EventOperationsAndHistory', '8.0.8');
    END IF;
END $EF$;
COMMIT;

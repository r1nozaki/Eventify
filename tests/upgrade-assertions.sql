DO $$ BEGIN
    IF (SELECT count(*) FROM "ParticipantRegistrations") <> 1 THEN RAISE EXCEPTION 'Registration lost'; END IF;
    IF NOT EXISTS (SELECT 1 FROM "RegistrationStatusHistory" h JOIN "ParticipantRegistrations" r ON r."Id"=h."RegistrationId"
        WHERE h."IsBaseline" AND h."Status"=1 AND h."PreviousStatus" IS NULL AND h."ChangedAt">r."CreatedAt")
        THEN RAISE EXCEPTION 'Incorrect historical baseline'; END IF;
    IF NOT EXISTS (SELECT 1 FROM "ParticipantRegistrations" WHERE "UpdatedAt"="CreatedAt")
        THEN RAISE EXCEPTION 'UpdatedAt was not backfilled'; END IF;
END $$;
UPDATE "ParticipantRegistrations" SET "Status"=3;
DO $$ BEGIN
    IF (SELECT count(*) FROM "RegistrationStatusHistory")<>2 THEN RAISE EXCEPTION 'Trigger not installed'; END IF;
    IF NOT EXISTS(SELECT 1 FROM "RegistrationStatusHistory" WHERE NOT "IsBaseline" AND "PreviousStatus"=1 AND "Status"=3)
        THEN RAISE EXCEPTION 'Transition not recorded'; END IF;
END $$;
SELECT 'PASS: populated database upgrade, truthful baseline and trigger';

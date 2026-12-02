-- Run only in a disposable database after applying the PRE-extension EF migration.
INSERT INTO "Users" ("Id","Username","Email","PasswordHash","Role","CreatedAt")
VALUES ('00000000-0000-0000-0000-000000000101','upgrade_fixture','upgrade@example.test','not-a-login-hash',0,now());
INSERT INTO "Events" ("Id","Title","Description","Date","Location","Capacity","CreatedAt","Category","Format")
VALUES ('00000000-0000-0000-0000-000000000102','Legacy event','Upgrade fixture',now()+interval '1 day','Kyiv',10,now(),'meetup','offline');
INSERT INTO "ParticipantRegistrations" ("Id","UserId","EventId","Status","CreatedAt")
VALUES ('00000000-0000-0000-0000-000000000103','00000000-0000-0000-0000-000000000101','00000000-0000-0000-0000-000000000102',1,now()-interval '1 day');

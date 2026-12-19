CREATE EXTENSION IF NOT EXISTS pgcrypto;

INSERT INTO "WorkshopSettings" ("MachineCount", "DailyWorkHours")
SELECT 8, 23.0
WHERE NOT EXISTS (SELECT 1 FROM "WorkshopSettings");

INSERT INTO "Users" ("UserName", "PasswordHash", "Role", "FullName", "IsActive")
VALUES ('admin', crypt('Admin123!', gen_salt('bf', 11)), 'Admin', 'Sistem Yöneticisi', true)
ON CONFLICT ("UserName") DO NOTHING;
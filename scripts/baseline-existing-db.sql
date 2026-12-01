-- One-time baseline for databases created by the pre-migrations EnsureCreated setup.
-- Take and verify a backup before running this script.
ALTER TABLE users
    ADD COLUMN IF NOT EXISTS is_email_verified boolean NOT NULL DEFAULT true,
    ADD COLUMN IF NOT EXISTS email_verification_token_hash character varying(64),
    ADD COLUMN IF NOT EXISTS email_verification_expires_at timestamp with time zone,
    ADD COLUMN IF NOT EXISTS password_reset_token_hash character varying(64),
    ADD COLUMN IF NOT EXISTS password_reset_expires_at timestamp with time zone;

CREATE UNIQUE INDEX IF NOT EXISTS ix_users_email_verification_token_hash
    ON users (email_verification_token_hash);
CREATE UNIQUE INDEX IF NOT EXISTS ix_users_password_reset_token_hash
    ON users (password_reset_token_hash);

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261201162059_InitialCreate', '10.0.15')
ON CONFLICT ("MigrationId") DO NOTHING;

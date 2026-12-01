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

DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
          AND column_name = 'MigrationId'
    ) AND NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
          AND column_name = 'migration_id'
    ) THEN
        ALTER TABLE public."__EFMigrationsHistory" RENAME COLUMN "MigrationId" TO migration_id;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
          AND column_name = 'ProductVersion'
    ) AND NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
          AND column_name = 'product_version'
    ) THEN
        ALTER TABLE public."__EFMigrationsHistory" RENAME COLUMN "ProductVersion" TO product_version;
    END IF;
END $$;

CREATE TABLE IF NOT EXISTS public."__EFMigrationsHistory" (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___efmigrationshistory PRIMARY KEY (migration_id)
);

INSERT INTO public."__EFMigrationsHistory" (migration_id, product_version)
VALUES ('20261201162059_InitialCreate', '10.0.15')
ON CONFLICT (migration_id) DO NOTHING;

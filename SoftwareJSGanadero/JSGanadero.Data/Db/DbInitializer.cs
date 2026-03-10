using System;
using Dapper;

namespace JSGanadero.Data.Db
{
    public static class DbInitializer
    {
        public static void EnsureCreatedAndMigrated()
        {
            using var conn = DbConnectionFactory.Create();

            // Tabla de control de migraciones
            conn.Execute(@"
CREATE TABLE IF NOT EXISTS __migrations (
id TEXT PRIMARY KEY,
applied_at TEXT NOT NULL
);");

            // Migración inicial (v1)
            ApplyMigrationIfNeeded(conn, "v1_init", GetV1Sql());

            // Migracion v2: nombre de animal para tarjetas y busqueda
            ApplyMigrationIfNeeded(conn, "v2_animal_name", GetV2Sql());
            // Migracion v3: campos adicionales de salud y cuidado
            ApplyMigrationIfNeeded(conn, "v3_animal_health", GetV3Sql());
            // Migracion v4: campos adicionales de historial completo
            ApplyMigrationIfNeeded(conn, "v4_animal_extended", GetV4Sql());
            // Migracion v5: tipo de producción
            ApplyMigrationIfNeeded(conn, "v5_production_type", GetV5Sql());
            // Migracion v6: tabla de producción lechera
            ApplyMigrationIfNeeded(conn, "v6_milk_production", GetV6Sql());
            // Migracion v7: actualizar production_type existentes a lechera
            ApplyMigrationIfNeeded(conn, "v7_update_production_types", GetV7Sql());
        }

        private static void ApplyMigrationIfNeeded(System.Data.IDbConnection conn, string id, string sql)
        {
            var exists = conn.ExecuteScalar<long>(
                "SELECT COUNT(1) FROM __migrations WHERE id = @id;",
                new { id }
            );

            if (exists > 0) return;

            using var tx = conn.BeginTransaction();
            conn.Execute(sql, transaction: tx);
            conn.Execute("INSERT INTO __migrations (id, applied_at) VALUES (@id, @at);",
                new { id, at = DateTime.UtcNow.ToString("o") }, tx);
            tx.Commit();
        }

        private static string GetV1Sql() => @"
-- FINCAS
CREATE TABLE IF NOT EXISTS farm (
id TEXT PRIMARY KEY,
name TEXT NOT NULL,
location TEXT NULL,
created_at TEXT NOT NULL,
updated_at TEXT NOT NULL,
deleted_at TEXT NULL
);

-- LOTES / POTREROS
CREATE TABLE IF NOT EXISTS herd_group (
id TEXT PRIMARY KEY,
farm_id TEXT NOT NULL,
name TEXT NOT NULL,
kind TEXT NULL,
is_active INTEGER NOT NULL DEFAULT 1,
created_at TEXT NOT NULL,
updated_at TEXT NOT NULL,
deleted_at TEXT NULL,
FOREIGN KEY(farm_id) REFERENCES farm(id)
);

-- ANIMALES
CREATE TABLE IF NOT EXISTS animal (
id TEXT PRIMARY KEY,
farm_id TEXT NOT NULL,
group_id TEXT NULL,
tag TEXT NOT NULL,                -- caravana / identificacion visible
rfid TEXT NULL,
species TEXT NOT NULL DEFAULT 'bovino',
sex TEXT NULL,
birth_date TEXT NULL,
age_months INTEGER NULL,
age_days INTEGER NULL,
status TEXT NOT NULL DEFAULT 'activo',
created_at TEXT NOT NULL,
updated_at TEXT NOT NULL,
deleted_at TEXT NULL,
FOREIGN KEY(farm_id) REFERENCES farm(id),
FOREIGN KEY(group_id) REFERENCES herd_group(id)
);

CREATE INDEX IF NOT EXISTS idx_animal_tag ON animal(tag);
CREATE INDEX IF NOT EXISTS idx_animal_farm ON animal(farm_id);

-- EVENTOS (todo es evento)
CREATE TABLE IF NOT EXISTS event (
id TEXT PRIMARY KEY,
farm_id TEXT NOT NULL,
animal_id TEXT NULL,
group_id TEXT NULL,
type TEXT NOT NULL,      -- SANIDAD, REPRO, MOVIMIENTO, PESO...
subtype TEXT NULL,       -- aftosa, preñez, parto...
event_date TEXT NOT NULL,
note TEXT NULL,
created_at TEXT NOT NULL,
updated_at TEXT NOT NULL,
deleted_at TEXT NULL,
FOREIGN KEY(farm_id) REFERENCES farm(id),
FOREIGN KEY(animal_id) REFERENCES animal(id),
FOREIGN KEY(group_id) REFERENCES herd_group(id)
);

CREATE INDEX IF NOT EXISTS idx_event_farm_date ON event(farm_id, event_date);
CREATE INDEX IF NOT EXISTS idx_event_animal ON event(animal_id);

-- DETALLES DE EVENTO (clave/valor)
CREATE TABLE IF NOT EXISTS event_detail (
id TEXT PRIMARY KEY,
event_id TEXT NOT NULL,
key TEXT NOT NULL,
value TEXT NULL,
created_at TEXT NOT NULL,
FOREIGN KEY(event_id) REFERENCES event(id)
);

-- LICENCIA (estado local)
CREATE TABLE IF NOT EXISTS license_state (
id TEXT PRIMARY KEY,
device_id TEXT NOT NULL,
license_payload TEXT NULL,
license_signature TEXT NULL,
valid_from TEXT NULL,
valid_until TEXT NULL,
plan TEXT NULL,
last_seen TEXT NULL,
created_at TEXT NOT NULL,
updated_at TEXT NOT NULL
);
";

        private static string GetV2Sql() => @"
ALTER TABLE animal ADD COLUMN name TEXT NULL;
    ";

    private static string GetV3Sql() => @"
ALTER TABLE animal ADD COLUMN weight REAL NULL;
ALTER TABLE animal ADD COLUMN is_sick INTEGER NOT NULL DEFAULT 0;
ALTER TABLE animal ADD COLUMN warning TEXT NULL;
ALTER TABLE animal ADD COLUMN special_care TEXT NULL;
ALTER TABLE animal ADD COLUMN suggestion TEXT NULL;
    ";

    private static string GetV4Sql() => @"
ALTER TABLE animal ADD COLUMN breed TEXT NULL;
ALTER TABLE animal ADD COLUMN color TEXT NULL;
ALTER TABLE animal ADD COLUMN origin TEXT NULL;
ALTER TABLE animal ADD COLUMN entry_date TEXT NULL;
ALTER TABLE animal ADD COLUMN purchase_price REAL NULL;
ALTER TABLE animal ADD COLUMN observations TEXT NULL;
    ";

    private static string GetV5Sql() => @"
ALTER TABLE animal ADD COLUMN production_type TEXT NULL DEFAULT 'mixto';
    ";

    private static string GetV6Sql() => @"
CREATE TABLE IF NOT EXISTS milk_production (
id TEXT PRIMARY KEY,
animal_id TEXT NOT NULL,
farm_id TEXT NOT NULL,
production_date TEXT NOT NULL,
morning_liters REAL NOT NULL DEFAULT 0,
afternoon_liters REAL NOT NULL DEFAULT 0,
evening_liters REAL NOT NULL DEFAULT 0,
total_liters REAL NOT NULL DEFAULT 0,
quality_score REAL NULL,
milk_price REAL NULL,
notes TEXT NULL,
created_at TEXT NOT NULL,
updated_at TEXT NOT NULL,
deleted_at TEXT NULL,
FOREIGN KEY(animal_id) REFERENCES animal(id),
FOREIGN KEY(farm_id) REFERENCES farm(id)
);

CREATE INDEX IF NOT EXISTS idx_milk_animal_date ON milk_production(animal_id, production_date);
CREATE INDEX IF NOT EXISTS idx_milk_farm ON milk_production(farm_id);
    ";

    private static string GetV7Sql() => @"
-- Actualizar animales existentes sin Production Type definido a 'lechera'
UPDATE animal 
SET production_type = 'lechera' 
WHERE production_type IS NULL OR production_type = '' OR production_type = 'mixto';
    ";
    }
}
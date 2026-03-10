using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JSGanadero.Core.Models;
using JSGanadero.Data.Db;

namespace JSGanadero.Data.Repositories
{
    public class FarmRepository
    {
        public IReadOnlyList<Farm> GetActive()
        {
            using var conn = DbConnectionFactory.Create();
            var rows = conn.Query<Farm>(@"
SELECT
    id AS Id,
    name AS Name,
    location AS Location,
    created_at AS CreatedAt,
    updated_at AS UpdatedAt,
    deleted_at AS DeletedAt
FROM farm
WHERE deleted_at IS NULL
ORDER BY name;");

            return rows.ToList();
        }

        public Farm Create(string name, string? location)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("El nombre de la finca es obligatorio.");
            }

            var now = DateTime.UtcNow;
            var farm = new Farm
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name.Trim(),
                Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(),
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            };

            using var conn = DbConnectionFactory.Create();
            conn.Execute(@"
INSERT INTO farm (id, name, location, created_at, updated_at, deleted_at)
VALUES (@Id, @Name, @Location, @CreatedAt, @UpdatedAt, @DeletedAt);", farm);

            return farm;
        }

        public void Update(string id, string name, string? location)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Id de finca invalido.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("El nombre de la finca es obligatorio.");
            }

            using var conn = DbConnectionFactory.Create();
            var affected = conn.Execute(@"
UPDATE farm
SET name = @Name,
    location = @Location,
    updated_at = @UpdatedAt
WHERE id = @Id
  AND deleted_at IS NULL;",
                new
                {
                    Id = id,
                    Name = name.Trim(),
                    Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(),
                    UpdatedAt = DateTime.UtcNow
                });

            if (affected == 0)
            {
                throw new InvalidOperationException("No se encontro la finca para actualizar.");
            }
        }

        public void SoftDelete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Id de finca invalido.");
            }

            using var conn = DbConnectionFactory.Create();
            var now = DateTime.UtcNow;
            var affected = conn.Execute(@"
UPDATE farm
SET deleted_at = @Now,
    updated_at = @Now
WHERE id = @Id
  AND deleted_at IS NULL;",
                new { Id = id, Now = now });

            if (affected == 0)
            {
                throw new InvalidOperationException("No se encontro la finca para eliminar.");
            }
        }
    }
}

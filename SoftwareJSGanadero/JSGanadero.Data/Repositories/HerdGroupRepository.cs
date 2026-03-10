using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JSGanadero.Core.Models;
using JSGanadero.Data.Db;

namespace JSGanadero.Data.Repositories
{
    public class HerdGroupRepository
    {
        public IReadOnlyList<HerdGroup> GetActiveByFarm(string farmId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
            {
                return Array.Empty<HerdGroup>();
            }

            using var conn = DbConnectionFactory.Create();
            var rows = conn.Query<HerdGroup>(@"
SELECT
    id AS Id,
    farm_id AS FarmId,
    name AS Name,
    kind AS Kind,
    is_active AS IsActive,
    created_at AS CreatedAt,
    updated_at AS UpdatedAt,
    deleted_at AS DeletedAt
FROM herd_group
WHERE farm_id = @FarmId
  AND deleted_at IS NULL
ORDER BY name;", new { FarmId = farmId });

            return rows.ToList();
        }

        public HerdGroup Create(string farmId, string name, string? kind, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(farmId))
            {
                throw new ArgumentException("Selecciona una finca valida.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("El nombre del lote/potrero es obligatorio.");
            }

            var now = DateTime.UtcNow;
            var group = new HerdGroup
            {
                Id = Guid.NewGuid().ToString("N"),
                FarmId = farmId,
                Name = name.Trim(),
                Kind = string.IsNullOrWhiteSpace(kind) ? null : kind.Trim(),
                IsActive = isActive,
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            };

            using var conn = DbConnectionFactory.Create();
            conn.Execute(@"
INSERT INTO herd_group (id, farm_id, name, kind, is_active, created_at, updated_at, deleted_at)
VALUES (@Id, @FarmId, @Name, @Kind, @IsActiveInt, @CreatedAt, @UpdatedAt, @DeletedAt);",
                new
                {
                    group.Id,
                    group.FarmId,
                    group.Name,
                    group.Kind,
                    IsActiveInt = group.IsActive ? 1 : 0,
                    group.CreatedAt,
                    group.UpdatedAt,
                    group.DeletedAt
                });

            return group;
        }

        public void Update(string id, string farmId, string name, string? kind, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Id de lote/potrero invalido.");
            }

            if (string.IsNullOrWhiteSpace(farmId))
            {
                throw new ArgumentException("Selecciona una finca valida.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("El nombre del lote/potrero es obligatorio.");
            }

            using var conn = DbConnectionFactory.Create();
            var affected = conn.Execute(@"
UPDATE herd_group
SET farm_id = @FarmId,
    name = @Name,
    kind = @Kind,
    is_active = @IsActiveInt,
    updated_at = @UpdatedAt
WHERE id = @Id
  AND deleted_at IS NULL;",
                new
                {
                    Id = id,
                    FarmId = farmId,
                    Name = name.Trim(),
                    Kind = string.IsNullOrWhiteSpace(kind) ? null : kind.Trim(),
                    IsActiveInt = isActive ? 1 : 0,
                    UpdatedAt = DateTime.UtcNow
                });

            if (affected == 0)
            {
                throw new InvalidOperationException("No se encontro el lote/potrero para actualizar.");
            }
        }

        public void SoftDelete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Id de lote/potrero invalido.");
            }

            using var conn = DbConnectionFactory.Create();
            var now = DateTime.UtcNow;
            var affected = conn.Execute(@"
UPDATE herd_group
SET deleted_at = @Now,
    updated_at = @Now
WHERE id = @Id
  AND deleted_at IS NULL;",
                new { Id = id, Now = now });

            if (affected == 0)
            {
                throw new InvalidOperationException("No se encontro el lote/potrero para eliminar.");
            }
        }
    }
}

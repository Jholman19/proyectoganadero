using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JSGanadero.Core.Models;

namespace JSGanadero.Data.Repositories
{
    public class AnimalRepository
    {
        /// <summary>
        /// Get all active animals (not soft-deleted)
        /// </summary>
        public IEnumerable<Animal> GetActive()
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Animal>(
                    "SELECT * FROM animal WHERE deleted_at IS NULL ORDER BY tag",
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get all active animals for a specific farm
        /// </summary>
        public IEnumerable<Animal> GetByFarm(string farmId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Animal>(
                    "SELECT * FROM animal WHERE farm_id = @FarmId AND deleted_at IS NULL ORDER BY tag",
                    new { FarmId = farmId },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get all active animals for a specific herd group (lote/potrero)
        /// </summary>
        public IEnumerable<Animal> GetByHerdGroup(string groupId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Animal>(
                    "SELECT * FROM animal WHERE group_id = @GroupId AND deleted_at IS NULL ORDER BY tag",
                    new { GroupId = groupId },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get animal by ID (including soft-deleted)
        /// </summary>
        public Animal GetById(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<Animal>(
                    "SELECT * FROM animal WHERE id = @Id",
                    new { Id = id },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Get animal by tag within a farm
        /// </summary>
        public Animal GetByTag(string tag, string farmId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<Animal>(
                    "SELECT * FROM animal WHERE tag = @Tag AND farm_id = @FarmId AND deleted_at IS NULL",
                    new { Tag = tag, FarmId = farmId },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Get animals by status within a farm (ej: "preñada", "parida")
        /// </summary>
        public IEnumerable<Animal> GetByStatus(string farmId, string status)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Animal>(
                    "SELECT * FROM animal WHERE farm_id = @FarmId AND status = @Status AND deleted_at IS NULL ORDER BY tag",
                    new { FarmId = farmId, Status = status },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get animals by species within a farm (multi-ganado support)
        /// </summary>
        public IEnumerable<Animal> GetBySpecies(string farmId, string species)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Animal>(
                    "SELECT * FROM animal WHERE farm_id = @FarmId AND species = @Species AND deleted_at IS NULL ORDER BY tag",
                    new { FarmId = farmId, Species = species },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Create a new animal
        /// </summary>
        public Animal Create(string farmId, string groupId, string tag, string rfid, string species, 
                           string sex, DateTime? birthDate, int? ageMonths, int? ageDays, string status)
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTime.Now;

            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    @"INSERT INTO animal (id, farm_id, group_id, tag, rfid, species, sex, birth_date, 
                      age_months, age_days, status, created_at, updated_at, deleted_at)
                      VALUES (@Id, @FarmId, @GroupId, @Tag, @Rfid, @Species, @Sex, @BirthDate, 
                      @AgeMonths, @AgeDays, @Status, @CreatedAt, @UpdatedAt, NULL)",
                    new
                    {
                        Id = id,
                        FarmId = farmId,
                        GroupId = groupId,
                        Tag = tag,
                        Rfid = rfid,
                        Species = species ?? "bovino",
                        Sex = sex,
                        BirthDate = birthDate,
                        AgeMonths = ageMonths,
                        AgeDays = ageDays,
                        Status = status ?? "activo",
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    commandTimeout: 30
                );

                return GetById(id);
            }
        }

        /// <summary>
        /// Update an existing animal
        /// </summary>
        public Animal Update(string id, string tag, string rfid, string species, 
                           string sex, DateTime? birthDate, int? ageMonths, int? ageDays, string status)
        {
            var now = DateTime.Now;

            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    @"UPDATE animal SET tag = @Tag, rfid = @Rfid, species = @Species, sex = @Sex, 
                      birth_date = @BirthDate, age_months = @AgeMonths, age_days = @AgeDays, 
                      status = @Status, updated_at = @UpdatedAt 
                      WHERE id = @Id",
                    new
                    {
                        Id = id,
                        Tag = tag,
                        Rfid = rfid,
                        Species = species,
                        Sex = sex,
                        BirthDate = birthDate,
                        AgeMonths = ageMonths,
                        AgeDays = ageDays,
                        Status = status,
                        UpdatedAt = now
                    },
                    commandTimeout: 30
                );

                return GetById(id);
            }
        }

        /// <summary>
        /// Soft delete an animal (sets deleted_at timestamp)
        /// </summary>
        public void SoftDelete(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    "UPDATE animal SET deleted_at = @DeletedAt, updated_at = @UpdatedAt WHERE id = @Id",
                    new { Id = id, DeletedAt = DateTime.Now, UpdatedAt = DateTime.Now },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Restore a soft-deleted animal
        /// </summary>
        public void Restore(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    "UPDATE animal SET deleted_at = NULL, updated_at = @UpdatedAt WHERE id = @Id",
                    new { Id = id, UpdatedAt = DateTime.Now },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Count active animals in a farm
        /// </summary>
        public int CountByFarm(string farmId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<int>(
                    "SELECT COUNT(*) FROM animal WHERE farm_id = @FarmId AND deleted_at IS NULL",
                    new { FarmId = farmId },
                    commandTimeout: 30
                );
            }
        }
    }
}

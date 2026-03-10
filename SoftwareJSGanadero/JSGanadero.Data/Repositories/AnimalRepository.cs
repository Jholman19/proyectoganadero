using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JSGanadero.Core.Models;
using JSGanadero.Data.Db;

namespace JSGanadero.Data.Repositories
{
    public class AnimalRepository
    {
        /// <summary>
        /// Get all active animals (not soft-deleted)
        /// </summary>
        public IReadOnlyList<Animal> GetActive()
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
        public IReadOnlyList<Animal> GetByFarm(string farmId)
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
        public IReadOnlyList<Animal> GetByHerdGroup(string groupId)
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
        public Animal? GetById(string id)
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
        public Animal? GetByTag(string tag, string farmId)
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
        public IReadOnlyList<Animal> GetByStatus(string farmId, string status)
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
        public IReadOnlyList<Animal> GetBySpecies(string farmId, string species)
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
        public Animal Create(string farmId, string groupId, string? name, string tag, string rfid, string species, 
                           string sex, string? breed, string? color, string? origin, DateTime? birthDate, DateTime? entryDate,
                           int? ageMonths, int? ageDays, decimal? weight, decimal? purchasePrice,
                           bool isSick, string? warning, string? specialCare, string? suggestion, string? observations, string status,
                           string? productionType = "mixto")
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTime.Now;

            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                                        @"INSERT INTO animal (id, farm_id, group_id, name, tag, rfid, species, sex, breed, color, origin,
                                            birth_date, entry_date, age_months, age_days, weight, purchase_price, is_sick, warning, 
                                            special_care, suggestion, observations, status, production_type, created_at, updated_at, deleted_at)
                                            VALUES (@Id, @FarmId, @GroupId, @Name, @Tag, @Rfid, @Species, @Sex, @Breed, @Color, @Origin,
                                            @BirthDate, @EntryDate, @AgeMonths, @AgeDays, @Weight, @PurchasePrice, @IsSick, @Warning, 
                                            @SpecialCare, @Suggestion, @Observations, @Status, @ProductionType, @CreatedAt, @UpdatedAt, NULL)",
                    new
                    {
                        Id = id,
                        FarmId = farmId,
                        GroupId = groupId,
                        Name = name,
                        Tag = tag,
                        Rfid = rfid,
                        Species = species ?? "bovino",
                        Sex = sex,
                        Breed = breed,
                        Color = color,
                        Origin = origin,
                        BirthDate = birthDate,
                        EntryDate = entryDate,
                        AgeMonths = ageMonths,
                        AgeDays = ageDays,
                        Weight = weight,
                        PurchasePrice = purchasePrice,
                        IsSick = isSick ? 1 : 0,
                        Warning = warning,
                        SpecialCare = specialCare,
                        Suggestion = suggestion,
                        Observations = observations,
                        Status = status ?? "activo",
                        ProductionType = productionType ?? "mixto",
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    commandTimeout: 30
                );

                return GetById(id) ?? throw new InvalidOperationException("No se pudo recuperar el animal recien creado.");
            }
        }

        /// <summary>
        /// Update an existing animal
        /// </summary>
        public Animal Update(string id, string? name, string tag, string rfid, string species, 
                           string sex, string? breed, string? color, string? origin, DateTime? birthDate, DateTime? entryDate,
                           int? ageMonths, int? ageDays, decimal? weight, decimal? purchasePrice,
                           bool isSick, string? warning, string? specialCare, string? suggestion, string? observations, string status,
                           string? productionType = "mixto")
        {
            var now = DateTime.Now;

            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                                        @"UPDATE animal SET name = @Name, tag = @Tag, rfid = @Rfid, species = @Species, sex = @Sex, 
                                            breed = @Breed, color = @Color, origin = @Origin, birth_date = @BirthDate, entry_date = @EntryDate,
                                            age_months = @AgeMonths, age_days = @AgeDays, weight = @Weight, purchase_price = @PurchasePrice,
                                            is_sick = @IsSick, warning = @Warning, special_care = @SpecialCare,
                                            suggestion = @Suggestion, observations = @Observations, status = @Status, production_type = @ProductionType, updated_at = @UpdatedAt 
                      WHERE id = @Id",
                    new
                    {
                        Id = id,
                        Name = name,
                        Tag = tag,
                        Rfid = rfid,
                        Species = species,
                        Sex = sex,
                        Breed = breed,
                        Color = color,
                        Origin = origin,
                        BirthDate = birthDate,
                        EntryDate = entryDate,
                        AgeMonths = ageMonths,
                        AgeDays = ageDays,
                        Weight = weight,
                        PurchasePrice = purchasePrice,
                        IsSick = isSick ? 1 : 0,
                        Warning = warning,
                        SpecialCare = specialCare,
                        Suggestion = suggestion,
                        Observations = observations,
                        Status = status,
                        ProductionType = productionType ?? "mixto",
                        UpdatedAt = now
                    },
                    commandTimeout: 30
                );

                return GetById(id) ?? throw new InvalidOperationException("No se pudo recuperar el animal actualizado.");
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

using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JSGanadero.Core.Models;
using JSGanadero.Data.Db;

namespace JSGanadero.Data.Repositories
{
    public class EventRepository
    {
        /// <summary>
        /// Get all active events (not soft-deleted)
        /// </summary>
        public IReadOnlyList<Event> GetActive()
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Event>(
                    "SELECT * FROM event WHERE deleted_at IS NULL ORDER BY event_date DESC",
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get all active events for a specific farm
        /// </summary>
        public IReadOnlyList<Event> GetByFarm(string farmId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Event>(
                    "SELECT * FROM event WHERE farm_id = @FarmId AND deleted_at IS NULL ORDER BY event_date DESC",
                    new { FarmId = farmId },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get all active events for a specific animal
        /// </summary>
        public IReadOnlyList<Event> GetByAnimal(string animalId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Event>(
                    "SELECT * FROM event WHERE animal_id = @AnimalId AND deleted_at IS NULL ORDER BY event_date DESC",
                    new { AnimalId = animalId },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get all active events for a specific herd group (lote/potrero)
        /// </summary>
        public IReadOnlyList<Event> GetByHerdGroup(string groupId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Event>(
                    "SELECT * FROM event WHERE group_id = @GroupId AND deleted_at IS NULL ORDER BY event_date DESC",
                    new { GroupId = groupId },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get events by type within a farm (ej: "SANIDAD", "REPRO")
        /// </summary>
        public IReadOnlyList<Event> GetByType(string farmId, string type)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Event>(
                    "SELECT * FROM event WHERE farm_id = @FarmId AND type = @Type AND deleted_at IS NULL ORDER BY event_date DESC",
                    new { FarmId = farmId, Type = type },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get events by date range within a farm
        /// </summary>
        public IReadOnlyList<Event> GetByDateRange(string farmId, DateTime from, DateTime to)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<Event>(
                    @"SELECT * FROM event 
                      WHERE farm_id = @FarmId 
                      AND event_date >= @From 
                      AND event_date <= @To 
                      AND deleted_at IS NULL 
                      ORDER BY event_date DESC",
                    new { FarmId = farmId, From = from, To = to },
                    commandTimeout: 30
                ).ToList();
            }
        }

        /// <summary>
        /// Get event by ID (including soft-deleted)
        /// </summary>
        public Event? GetById(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<Event>(
                    "SELECT * FROM event WHERE id = @Id",
                    new { Id = id },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Create a new event
        /// </summary>
        public Event Create(string farmId, string? animalId, string? groupId, 
                          string type, string? subtype, DateTime eventDate, string? note)
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTime.Now;

            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    @"INSERT INTO event (id, farm_id, animal_id, group_id, type, subtype, 
                      event_date, note, created_at, updated_at, deleted_at)
                      VALUES (@Id, @FarmId, @AnimalId, @GroupId, @Type, @Subtype, 
                      @EventDate, @Note, @CreatedAt, @UpdatedAt, NULL)",
                    new
                    {
                        Id = id,
                        FarmId = farmId,
                        AnimalId = animalId,
                        GroupId = groupId,
                        Type = type,
                        Subtype = subtype,
                        EventDate = eventDate,
                        Note = note,
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    commandTimeout: 30
                );

                return GetById(id)!;
            }
        }

        /// <summary>
        /// Update an existing event
        /// </summary>
        public Event Update(string id, string type, string? subtype, 
                          DateTime eventDate, string? note)
        {
            var now = DateTime.Now;

            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    @"UPDATE event SET type = @Type, subtype = @Subtype, 
                      event_date = @EventDate, note = @Note, updated_at = @UpdatedAt 
                      WHERE id = @Id",
                    new
                    {
                        Id = id,
                        Type = type,
                        Subtype = subtype,
                        EventDate = eventDate,
                        Note = note,
                        UpdatedAt = now
                    },
                    commandTimeout: 30
                );

                return GetById(id)!;
            }
        }

        /// <summary>
        /// Soft delete an event (sets deleted_at timestamp)
        /// </summary>
        public void SoftDelete(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    "UPDATE event SET deleted_at = @DeletedAt, updated_at = @UpdatedAt WHERE id = @Id",
                    new { Id = id, DeletedAt = DateTime.Now, UpdatedAt = DateTime.Now },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Restore a soft-deleted event
        /// </summary>
        public void Restore(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    "UPDATE event SET deleted_at = NULL, updated_at = @UpdatedAt WHERE id = @Id",
                    new { Id = id, UpdatedAt = DateTime.Now },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Count active events in a farm
        /// </summary>
        public int CountByFarm(string farmId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<int>(
                    "SELECT COUNT(*) FROM event WHERE farm_id = @FarmId AND deleted_at IS NULL",
                    new { FarmId = farmId },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Count events by type in a farm
        /// </summary>
        public int CountByType(string farmId, string type)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<int>(
                    "SELECT COUNT(*) FROM event WHERE farm_id = @FarmId AND type = @Type AND deleted_at IS NULL",
                    new { FarmId = farmId, Type = type },
                    commandTimeout: 30
                );
            }
        }
    }
}

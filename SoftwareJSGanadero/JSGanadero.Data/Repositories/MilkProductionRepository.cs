using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JSGanadero.Core.Models;
using JSGanadero.Data.Db;

namespace JSGanadero.Data.Repositories
{
    /// <summary>
    /// Repositorio para registros de producción de leche
    /// </summary>
    public class MilkProductionRepository
    {
        public IReadOnlyList<MilkProduction> GetAll()
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<MilkProduction>(
                    "SELECT * FROM milk_production WHERE is_active = 1 ORDER BY milk_date DESC",
                    commandTimeout: 30
                ).ToList();
            }
        }

        public IReadOnlyList<MilkProduction> GetByAnimal(string animalId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<MilkProduction>(
                    "SELECT * FROM milk_production WHERE animal_id = @AnimalId AND is_active = 1 ORDER BY milk_date DESC",
                    new { AnimalId = animalId },
                    commandTimeout: 30
                ).ToList();
            }
        }

        public IReadOnlyList<MilkProduction> GetByDateRange(string animalId, DateTime fromDate, DateTime toDate)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.Query<MilkProduction>(
                    "SELECT * FROM milk_production WHERE animal_id = @AnimalId AND milk_date BETWEEN @FromDate AND @ToDate AND is_active = 1 ORDER BY milk_date DESC",
                    new { AnimalId = animalId, FromDate = fromDate, ToDate = toDate },
                    commandTimeout: 30
                ).ToList();
            }
        }

        public MilkProduction? GetLastByAnimal(string animalId)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<MilkProduction>(
                    "SELECT TOP 1 * FROM milk_production WHERE animal_id = @AnimalId AND is_active = 1 ORDER BY milk_date DESC",
                    new { AnimalId = animalId },
                    commandTimeout: 30
                );
            }
        }

        public MilkProduction Create(
            string animalId,
            DateTime milkDate,
            decimal liters,
            string quality = "Normal",
            TimeSpan? milkTime = null,
            string? notes = null,
            decimal? ordeoCost = null,
            decimal? pricePerLiter = null)
        {
            var id = Guid.NewGuid().ToString();
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    @"INSERT INTO milk_production 
                      (id, animal_id, milk_date, milk_time, liters, quality, notes, ordeo_cost, price_per_liter, created_at, updated_at, is_active)
                      VALUES (@Id, @AnimalId, @MilkDate, @MilkTime, @Liters, @Quality, @Notes, @OrdeoCost, @PricePerLiter, @CreatedAt, @UpdatedAt, 1)",
                    new
                    {
                        Id = id,
                        AnimalId = animalId,
                        MilkDate = milkDate.Date,
                        MilkTime = milkTime,
                        Liters = liters,
                        Quality = quality,
                        Notes = notes,
                        OrdeoCost = ordeoCost,
                        PricePerLiter = pricePerLiter,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    },
                    commandTimeout: 30
                );

                return new MilkProduction
                {
                    Id = id,
                    AnimalId = animalId,
                    MilkDate = milkDate,
                    MilkTime = milkTime,
                    Liters = liters,
                    Quality = quality,
                    Notes = notes,
                    OrdeoCost = ordeoCost,
                    PricePerLiter = pricePerLiter,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    IsActive = true
                };
            }
        }

        /// <summary>
        /// Actualizar un registro de producción de leche
        /// </summary>
        public MilkProduction Update(
            string id,
            string animalId,
            DateTime milkDate,
            decimal liters,
            string quality = "Normal",
            TimeSpan? milkTime = null,
            string? notes = null,
            decimal? ordeoCost = null,
            decimal? pricePerLiter = null)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    @"UPDATE milk_production 
                      SET milk_date = @MilkDate, milk_time = @MilkTime, liters = @Liters, quality = @Quality, 
                          notes = @Notes, ordeo_cost = @OrdeoCost, price_per_liter = @PricePerLiter, updated_at = @UpdatedAt
                      WHERE id = @Id",
                    new
                    {
                        Id = id,
                        MilkDate = milkDate.Date,
                        MilkTime = milkTime,
                        Liters = liters,
                        Quality = quality,
                        Notes = notes,
                        OrdeoCost = ordeoCost,
                        PricePerLiter = pricePerLiter,
                        UpdatedAt = DateTime.Now
                    },
                    commandTimeout: 30
                );

                return new MilkProduction
                {
                    Id = id,
                    AnimalId = animalId,
                    MilkDate = milkDate,
                    MilkTime = milkTime,
                    Liters = liters,
                    Quality = quality,
                    Notes = notes,
                    OrdeoCost = ordeoCost,
                    PricePerLiter = pricePerLiter,
                    UpdatedAt = DateTime.Now,
                    IsActive = true
                };
            }
        }

        /// <summary>
        /// Eliminar suave un registro (soft delete)
        /// </summary>
        public void SoftDelete(string id)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                conn.Execute(
                    "UPDATE milk_production SET is_active = 0, updated_at = @UpdatedAt WHERE id = @Id",
                    new { Id = id, UpdatedAt = DateTime.Now },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Obtener producción total diaria de todas las vacas
        /// </summary>
        public decimal GetDailyTotalProduction(DateTime date)
        {
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<decimal>(
                    "SELECT ISNULL(SUM(liters), 0) FROM milk_production WHERE CAST(milk_date AS DATE) = @Date AND is_active = 1",
                    new { Date = date.Date },
                    commandTimeout: 30
                );
            }
        }

        /// <summary>
        /// Obtener promedio de litros por vaca en período
        /// </summary>
        public decimal GetAverageProductionPerAnimal(string animalId, int days = 30)
        {
            var fromDate = DateTime.Now.AddDays(-days);
            using (var conn = DbConnectionFactory.Create())
            {
                return conn.QueryFirstOrDefault<decimal>(
                    "SELECT ISNULL(AVG(liters), 0) FROM milk_production WHERE animal_id = @AnimalId AND milk_date >= @FromDate AND is_active = 1",
                    new { AnimalId = animalId, FromDate = fromDate },
                    commandTimeout: 30
                );
            }
        }
    }
}

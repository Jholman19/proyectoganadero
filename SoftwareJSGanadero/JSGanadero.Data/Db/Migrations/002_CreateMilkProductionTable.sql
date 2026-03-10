-- Crear tabla milk_production para registros de ordeño
CREATE TABLE IF NOT EXISTS milk_production (
    id VARCHAR(36) PRIMARY KEY,
    animal_id VARCHAR(36) NOT NULL,
    milk_date DATE NOT NULL,
    milk_time TIME NULL,
    liters DECIMAL(10,2) NOT NULL,
    quality VARCHAR(50) DEFAULT 'Normal',  -- Normal, Baja, Excelente
    notes TEXT NULL,
    ordeo_cost DECIMAL(10,2) NULL,
    price_per_liter DECIMAL(10,2) NULL,
    created_at DATETIME NOT NULL,
    updated_at DATETIME NOT NULL,
    is_active BOOLEAN DEFAULT 1,
    
    FOREIGN KEY (animal_id) REFERENCES animal(id),
    INDEX idx_animal_date (animal_id, milk_date DESC),
    INDEX idx_milk_date (milk_date DESC)
);

-- Comentarios para documentación
-- Tabla para registrar la producción diaria de leche de cada animal
-- milk_time: Hora del ordeño (para ordeño manual)
-- quality: Calidad de la leche (detecta problemas como mastitis)
-- price_per_liter: Para cálculos de rentabilidad

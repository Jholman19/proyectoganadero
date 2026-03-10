-- Agregar columna de tipo de producción al animal
ALTER TABLE animal ADD COLUMN production_type VARCHAR(50) DEFAULT 'mixto';

-- Comentarios para documentación
-- production_type: Tipo de producción del animal
-- Valores posibles: lechera, carne, levante, doble, mixto, otro
-- Permite categorizar la operación y aplicar diferentes métricas según tipo

-- Práctica 4: Catálogo de videojuegos - interfaz natural y componentes
-- (amplía el script de la Práctica 3 con la tabla Juegos)
CREATE DATABASE IF NOT EXISTS catalogo_videojuegos;
USE catalogo_videojuegos;

-- ───────────── Usuarios (Práctica 3) ─────────────
CREATE TABLE IF NOT EXISTS Usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre_usuario VARCHAR(50) NOT NULL UNIQUE,
    password VARCHAR(100) NOT NULL
);

-- Usuarios de prueba
INSERT IGNORE INTO Usuarios (nombre_usuario, password) VALUES
('admin', '1234'),
('usuario', '12345');

-- ───────────── Juegos (Práctica 4) ─────────────
-- caratula: nombre del archivo de imagen dentro de la carpeta img del proyecto
CREATE TABLE IF NOT EXISTS Juegos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    titulo VARCHAR(100) NOT NULL UNIQUE,
    plataforma VARCHAR(50) NOT NULL,
    precio DECIMAL(6,2) NOT NULL CHECK (precio >= 0),
    caratula VARCHAR(255) NULL
);

-- Juegos de prueba
INSERT IGNORE INTO Juegos (titulo, plataforma, precio, caratula) VALUES
('Beyond: Two Souls', 'PS4', 19.99, 'beyondtwosouls.jpg'),
('Cyberpunk 2077', 'PC', 29.99, 'cyberpunk-box.jpg'),
('Elden Ring', 'PS5', 49.99, 'eldenring.jpeg'),
('Hollow Knight', 'Nintendo Switch', 14.99, 'hollowknight.jpg'),
('The Witcher 3', 'PC', 9.99, 'thewitcher3.jpg'),
('Stardew Valley', 'PC', 13.99, 'stardewvalley.jpg');

SELECT * FROM Usuarios;
SELECT * FROM Juegos;

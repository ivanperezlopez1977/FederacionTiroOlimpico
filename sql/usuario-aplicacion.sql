-- Ejecutar como administrador de MySQL. Sustituye los dos marcadores y NO guardes aquí las contraseñas.

-- 1. Usuario de la aplicación: solo datos, sin permisos sobre el esquema
CREATE USER IF NOT EXISTS 'federacion_app'@'%' IDENTIFIED BY '<PASSWORD_APP>';
ALTER USER 'federacion_app'@'%' IDENTIFIED BY '<PASSWORD_APP>';
GRANT SELECT, INSERT, UPDATE, DELETE ON `FederacionTiroOlimpicoDB`.* TO 'federacion_app'@'%';

-- 2. 
ALTER USER IF EXISTS 'root'@'localhost' IDENTIFIED BY '<PASSWORD_ROOT>';
ALTER USER IF EXISTS 'root'@'%' IDENTIFIED BY '<PASSWORD_ROOT>';

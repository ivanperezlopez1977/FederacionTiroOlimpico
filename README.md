# Federación de Tiro Olímpico

Ejemplo práctico de desarrollo .NET 10 y MAUI con EF Core y MySQL.

| Proyecto | Función |
|---|---|
| `FederacionTiroOlimpicoModelo` | Entidades |
| `FederacionTiroOlimpicoEntity` | Contexto EF Core y migraciones |
| `FederacionTiroOlimpicoFake` | Datos de prueba |
| `FederacionTiroOlimpicoConsola` | Migra la base de datos y carga datos de prueba |
| `FederacionTiroOlimpicoMaui` | Aplicación |
| `FederacionTiroOlimpicoTests` | Pruebas de regresión |

## Puesta en marcha

1. Arranca MySQL 8 o posterior, accesible solo desde este equipo:

       docker run --name MySql_FederacionTiroOlimpico -e MYSQL_ROOT_PASSWORD=<PASSWORD_ROOT> -p 127.0.0.1:3306:3306 -d mysql:latest

2. Crea `appsettings.Admin.json` en la raíz (lo usan la consola y `dotnet ef`):

       { "ConnectionStrings": { "User": "root", "Password": "<PASSWORD_ROOT>" } }

3. Aplica las migraciones:

       dotnet ef database update --project FederacionTiroOlimpicoEntity --startup-project FederacionTiroOlimpicoConsola

4. Ejecuta `sql/usuario-aplicacion.sql` con tus contraseñas.
5. Crea `FederacionTiroOlimpicoMaui/appsettings.Local.json` y compila la app:

       { "ConnectionStrings": { "User": "federacion_app", "Password": "<PASSWORD_APP>" } }

Los dos ficheros de credenciales están en `.gitignore`. `appsettings.Local.json` **se incrusta en la
aplicación**: no pongas en él un administrador. Por el mismo motivo, `Inicio:NuevaMigracion` no
funciona con el usuario de la aplicación; las migraciones se aplican con la consola o `dotnet ef`.

`ConnectionStrings:ServerVersion` es la versión mínima de MySQL para la que se genera el SQL.

## Nueva migración

    dotnet ef migrations add <Nombre> --project FederacionTiroOlimpicoEntity --startup-project FederacionTiroOlimpicoConsola

## Pruebas

    dotnet test FederacionTiroOlimpicoTests

No necesitan MySQL: usan SQLite en memoria.

## Reglas de negocio

- La inscripción termina 7 días antes de la competición.
- Una competición finalizada no admite cambios.
- Una tirada con puntuación, o de una competición ya celebrada, no puede perder la admisión.
- Si la modalidad no define puntuación máxima, el tope es 1200.

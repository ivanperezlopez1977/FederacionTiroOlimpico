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

3. Ejecuta la consola y elige la opción 3 (o la 1 y después la 2):

       dotnet run --project FederacionTiroOlimpicoConsola

   | Opción | Qué hace |
   |---|---|
   | 1 | Crea la base de datos o aplica las migraciones pendientes |
   | 2 | Carga los datos de prueba (solo si está vacía) |
   | 3 | Borra la base de datos, la vuelve a crear y carga los datos de prueba |

   Usuarios de prueba: `usuario-Director-0`, `usuario-Coordinador-0`, `usuario-Deportista-0..2`, contraseña `1234`.

4. Ejecuta `sql/usuario-aplicacion.sql` con tus contraseñas (una sola vez: los permisos se conservan
   aunque borres y recrees la base de datos).
5. Crea `FederacionTiroOlimpicoMaui/appsettings.Local.json` y compila la app:

       { "ConnectionStrings": { "User": "federacion_app", "Password": "<PASSWORD_APP>" } }

Los dos ficheros de credenciales están en `.gitignore`. `appsettings.Local.json` **se incrusta en la
aplicación**: no pongas en él un administrador. La app nunca modifica el esquema; eso se hace
siempre con la consola.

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

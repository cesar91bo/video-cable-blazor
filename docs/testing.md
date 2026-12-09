# Pruebas y comprobaciones

## Qué existe y cómo ejecutarlo

La solución principal incluye los tres proyectos de la aplicación. `ReportesChecks` y `ArcaChecks` son ejecutables de consola y se inician por separado. Hoy `dotnet test VideoCable.slnx` no ejecuta estas comprobaciones. El repositorio auditado carece de workflows versionados de CI y de proyectos xUnit.

```powershell
dotnet build VideoCable.slnx
dotnet run --project tests/ReportesChecks/ReportesChecks.csproj
dotnet run --project tests/ArcaChecks/ArcaChecks.csproj
```

| Comprobación | Cobertura actual |
| --- | --- |
| `ReportesChecks` | Agregados de reportes y aviso de límite ARCA. Usa código enlazado de la aplicación y carece de dependencia de SQL Server. |
| `ArcaChecks` | Reglas fiscales, límites de identificación, SOAP, QR, protección de secretos de prueba y respuestas WSFEv1 mediante un `HttpMessageHandler` simulado. |
| `ArcaChecks --sql` | Amplía la cobertura con una base LocalDB temporal. Aplica migraciones y ejercita escenarios de persistencia, cobranza y recuperación. Crea y elimina su propia base de prueba. |

Para la variante SQL, se necesita LocalDB en Windows y permiso para crear una base temporal. Se ejecuta con `dotnet run --project tests/ArcaChecks/ArcaChecks.csproj -- --sql`. El código del ejecutable se encuentra en [ArcaChecks](../tests/ArcaChecks/Program.cs) y [ReportesChecks](../tests/ReportesChecks/Program.cs).

## Línea base del 9 de diciembre de 2026

- `dotnet build VideoCable.slnx --no-restore` completó con cero errores. Advertencias observadas `NU1902` y `NU1903` por `System.Security.Cryptography.Pkcs` 10.0.9, y `CS8601` en `Configuracion.razor`. [Aviso moderado](https://github.com/advisories/GHSA-2fmv-rv2c-59x7), [aviso alto](https://github.com/advisories/GHSA-846f-f764-76mx).
- `ReportesChecks` pasó 19 comprobaciones. `ArcaChecks` pasó 33 en modo simulado después de compilar el proyecto y ejecutarlo con `--no-build --no-restore`. La variante `--sql`, la interfaz y la comunicación real con ARCA quedan fuera de esta línea base.

## Cobertura siguiente

1. Ejecutar los checks existentes en CI. Mantener la variante SQL en un entorno desechable con el proveedor real.
2. Incorporar xUnit v3 cuando se empiece a ampliar la cobertura. Registrar el proyecto y el comando de ejecución en la solución y CI. Empezar por generación duplicada, cobro parcial y cambios de saldo concurrentes, además de invariantes fiscales que carezcan de un caso reproducible.
3. Verificar traducción LINQ, índices únicos, `RowVersion`, transacciones y migraciones con SQL Server. Usar respuestas SOAP simuladas para rechazo, timeout, consulta incierta y recuperación. Reservar homologación para validar el circuito fiscal completo con autorización operativa.
4. Para una pantalla Razor, verificar carga, estado vacío, validaciones, persistencia y recarga desde la ruta normal. Para una búsqueda, comprobar coincidencias, ausencia de resultados, limpieza rápida y relación con los filtros vigentes.

Referencias [xUnit v3](https://xunit.net/docs/getting-started/v3/getting-started), [estrategias para probar EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy).

# Base de datos y migraciones

## Fuentes del esquema

El proveedor es SQL Server y la configuración de conexión se llama `ConnectionStrings:DefaultConnection`. Los `DbSet` están en [AppDbContext](../VideoCable.Infrastructure/Data/AppDbContext.cs). EF Core carga las configuraciones de [`Configurations/`](../VideoCable.Infrastructure/Configurations) desde el ensamblado de Infrastructure. El historial de código y `AppDbContextModelSnapshot` viven en [`Data/Migrations/`](../VideoCable.Infrastructure/Data/Migrations). La última migración versionada observada es `20261012011445_CompletarFacturacionArca`. Para conocer el estado aplicado en una base, consultá su historial de migraciones.

| Área | Relaciones e invariantes a revisar |
| --- | --- |
| Abonados | `Cliente` tiene código único e índices únicos filtrados para CUIT y documento. `Suscripcion` enlaza cliente, plan y caja. El historial de estados se guarda en `SuscripcionEstadoHistorial`. |
| Facturación | `Factura` tiene una restricción única por `SuscripcionId`, `PeriodoAnio` y `PeriodoMes`. Persiste snapshots del cliente, servicio, caja y empresa. `FacturaItem` conserva detalle e importes. `Factura.RowVersion` participa del control de concurrencia. |
| Fiscal | `FacturaElectronica` tiene una fila única por factura y un índice filtrado para la numeración reservada. `PuntoVenta` tiene una clave única por empresa, ambiente y número. Revisá también `CertificadoEmpresa` y `AfipToken` al cambiar credenciales. |
| Cobranza y caja | `Pago` se vincula a `PagoDetalle`, `PagoAplicacion` y `CajaDiaria`. Una aplicación por par pago/factura. `MovimientoCaja` registra el movimiento y puede referir al pago. Un índice filtrado restringe la cantidad de cajas abiertas. |

Verificá longitudes, precisión decimal, claves foráneas, eliminación, `IsDeleted` y filtros de índices en la configuración de cada entidad. Confirmá cómo filtran bajas los consumidores de la consulta. Antes de optimizar, revisá el SQL generado y, con datos representativos en desarrollo, el plan de ejecución y la selectividad de los índices. [Diseño de índices de SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/sql-server-index-design-guide).

## Flujo de revisión

1. Compará el modelo, la configuración y el snapshot. Si hay cambio de esquema, definí cómo conservar o completar los datos existentes y cómo comprobar el resultado.
2. Verificá las herramientas con `dotnet ef --version`. El entorno auditado tiene EF CLI 10.0.9 y el repositorio carece de un manifiesto local de herramientas. Los parámetros de proyecto y arranque corresponden a la estructura observada.
3. Generá la migración y, según el destino, un script acotado al tramo de migraciones o idempotente. Revisá `Up`, `Down`, el diff del snapshot y el SQL por renombres, pérdida de datos, nulabilidad, tiempos de bloqueo y operaciones ajenas al cambio.
4. Ensayá el cambio en una base desechable y en una copia de prueba representativa. Si el rollback es destructivo, acordá la estrategia de restauración antes de aplicar cambios reales.

```powershell
dotnet ef migrations add NombreDelCambio --project VideoCable.Infrastructure --startup-project VideoCable.Web --output-dir Data/Migrations
dotnet ef migrations script --idempotent --project VideoCable.Infrastructure --startup-project VideoCable.Web
```

El arranque actual invoca `DatabaseSeeder.SeedAsync`, que ejecuta `MigrateAsync` y actualiza la empresa base. También invoca `ArcaSecretos.MigrarLegadosAsync`. Antes de iniciar la Web o una operación EF que necesite el host, configurá una base de desarrollo separada. La separación de permisos del usuario de aplicación y el ejecutor de migraciones es una propuesta de despliegue. [Aplicación de migraciones en EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying).

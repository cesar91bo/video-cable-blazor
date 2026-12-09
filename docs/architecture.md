# Arquitectura de Video Cable

## Estado verificado el 9 de diciembre de 2026

Los tres proyectos de [VideoCable.slnx](../VideoCable.slnx) apuntan a `net10.0`. Infrastructure y Web referencian EF Core 10.0.9. Infrastructure registra el proveedor SQL Server. Los dos proyectos de comprobaciones están en `tests/`, fuera de la solución principal.

| Proyecto | Responsabilidad y referencias |
| --- | --- |
| `VideoCable.Domain` | Entidades, enumeraciones y base auditable. Carece de referencias a proyectos de la solución. |
| `VideoCable.Infrastructure` | Referencia Domain. Contiene `AppDbContext`, configuraciones por entidad, migraciones, carga inicial, `CobranzaService` y servicios ARCA. Usa EF Core SQL Server, QRCoder y criptografía PKCS. |
| `VideoCable.Web` | Referencia Domain e Infrastructure. Registra dependencias en `Program.cs`, hospeda componentes Razor Interactive Server y contiene consultas, orquestación y reglas de algunos módulos. `Services/ResumenReporte.cs` calcula agregados de reportes. |

### Recorridos implementados

- **Operación de abonados.** `Clientes`, `Servicios`, `CajasDistribucion`, `Suscripciones` y `Reclamos` administran clientes, planes, cajas, instalaciones y atención técnica. El modelo de suscripción enlaza cliente, plan y caja.
- **Facturación interna.** `FacturacionMensual.razor` consulta SQL Server, genera facturas X por suscripción y período, y permite carga manual. `FacturaImprimir.razor` presenta el comprobante. La generación reside en el componente Razor.
- **Cobranza y caja.** `Cobranza.razor` delega el registro a `CobranzaService`, que administra el contexto y la transacción. `CajaDiaria`, `EstadoCuenta`, `ReporteDeudas`, `Reportes` y `ComprobantePago` cubren operación y consulta. Existe también una pantalla de presupuestos.
- **Emisión fiscal.** Las páginas de configuración y facturación llaman a los servicios ARCA de Infrastructure. El código implementa WSAA, WSFEv1, CAE, recuperación y QR. La habilitación real de cada empresa y ambiente requiere verificación operativa. [Integración ARCA](arca-integration.md).

## Evolución recomendada

| Situación actual | Cambio incremental y criterio |
| --- | --- |
| Facturación mensual concentra UI, consulta, carga manual y generación. | Al modificar generación, extraer el caso de uso si permite probar la regla sin montar Razor. La pantalla conserva estado de UI y presentación. `CobranzaService` da un ejemplo de una operación con unidad de trabajo propia. |
| Conviven páginas con `AppDbContext` inyectado directamente y servicios con `IDbContextFactory<AppDbContext>`. | Preferir un contexto por operación al tocar flujos interactivos con consultas superpuestas o transacciones. Verificar reentrancia, cancelación y el resultado de la búsqueda más reciente. |
| `Program.cs` registra antiforgery y HTTPS. En el código Web revisado no aparecen configuración de autenticación ni controles de autorización de rutas. | Confirmar si el despliegue protege el acceso con infraestructura externa. Si corresponde, acordar identidad, roles y autorización de servidor para caja, emisión, configuración y certificados antes de ampliar acceso. |
| Las dependencias se organizan en tres proyectos. | Mantener esta estructura. Considerar un proyecto de aplicación solo si aparecen varios casos de uso compartidos que justifiquen una frontera propia. Aplicar SOLID a responsabilidades concretas y usar interfaces en límites donde faciliten pruebas o sustitución. |

Fuentes del código [Program.cs](../VideoCable.Web/Program.cs), [Facturación mensual](../VideoCable.Web/Components/Pages/FacturacionMensual.razor) y [CobranzaService](../VideoCable.Infrastructure/Services/CobranzaService.cs). Referencias [Blazor y EF Core](https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core?view=aspnetcore-10.0), [autenticación y autorización en Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/?view=aspnetcore-10.0).

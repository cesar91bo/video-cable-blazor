# Reglas de negocio

## Implementadas y verificadas en código

| Área | Comportamiento observado | Referencia |
| --- | --- | --- |
| Suscripciones y precios | La facturación mensual evalúa suscripciones activas. Toma el precio actual guardado en la suscripción, de modo que editar el catálogo por sí solo no recalcula facturas anteriores. | [Facturación mensual](../VideoCable.Web/Components/Pages/FacturacionMensual.razor) |
| Período | La factura interna se genera por suscripción, año y mes. Una factura existente ocupa esa combinación. La carga manual permite registrar períodos anteriores con importes y fechas explícitos. | [Facturación mensual](../VideoCable.Web/Components/Pages/FacturacionMensual.razor), [configuración de Factura](../VideoCable.Infrastructure/Configurations/FacturaConfiguration.cs) |
| Cobranza | La caja debe estar abierta y el monto ser positivo, con hasta dos decimales. Se comprueba que el saldo no haya cambiado y que el pago no supere la deuda. Se aplica primero al período más antiguo y luego por ID dentro de ese período. | [CobranzaService](../VideoCable.Infrastructure/Services/CobranzaService.cs) |
| Pago parcial y caja | La factura queda parcial o pagada según lo aplicado. Pago, aplicaciones y un movimiento de caja se guardan en la misma transacción. | [CobranzaService](../VideoCable.Infrastructure/Services/CobranzaService.cs) |
| ARCA | La factura X es interna. La preparación fiscal determina A/B/C, calcula IVA y separa los estados de emisión y cobranza. La emisión solicita CAE de forma explícita. El aviso de límite mensual configurable comienza al 80 % del acumulado proyectado. | [Integración ARCA](arca-integration.md), [reglas fiscales](../VideoCable.Infrastructure/Services/Arca/ArcaFiscalRules.cs) |

## Decisiones confirmadas en el diseño

- La suscripción es el vínculo operativo entre cliente, servicio y caja de distribución.
- La deuda se sigue por factura y se cancela a través de aplicaciones de pago. Las condiciones de cobranza y la autorización fiscal se gestionan por separado.
- La facturación conserva datos históricos en snapshots. Si se modifica su actualización en preparación o emisión, verificá el efecto sobre comprobantes emitidos y recuperación fiscal.

Estas decisiones figuran en el [plan original](../PLAN_RECONSTRUCCION_VIDEO_CABLE_BLAZOR.md) y se reflejan en las entidades y flujos descritos. El plan original también contiene propuestas históricas.

## Pendientes de decisión o confirmación

- La [guía operativa anterior](ARCA-pruebas-y-produccion.md) indica identificación obligatoria para toda factura fiscal. El código y `ArcaChecks` permiten documento fiscal `99/0` para consumidor final en B/C bajo el umbral codificado. Alinear la guía con el comportamiento aprobado y confirmar la vigencia del umbral con ARCA y el responsable contable antes de cambiar la regla.
- Confirmar el criterio operativo y los permisos para anulación, devolución y reversión de caja antes de diseñar cambios en esos recorridos.

## Ideas futuras

- Notas de crédito y débito, recargos automáticos y políticas automáticas de morosidad. Requieren definición, ejemplos y pruebas de aceptación antes de incorporarlas como reglas vigentes.

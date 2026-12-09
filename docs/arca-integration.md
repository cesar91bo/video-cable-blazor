# Integración ARCA

## Flujo implementado

| Componente | Función |
| --- | --- |
| `ArcaCertificadoService` y `ArcaSecretos` | Gestión de certificados PFX/P12 con clave privada y contraseña. Protección de archivos, contraseñas y credenciales almacenadas mediante ASP.NET Core Data Protection. |
| `ArcaAuthService` | Firma la solicitud WSAA mediante CMS, obtiene el ticket para `wsfe` y reutiliza credenciales por empresa, ambiente y servicio mientras conservan vigencia suficiente. |
| `ArcaFiscalRules` | Prepara facturas A/B/C, valida condición y documento, valida fechas y calcula el desglose de IVA. |
| `ArcaWsfeClient` | Arma y procesa SOAP para validar puntos de venta, consultar numeración, solicitar CAE y consultar comprobantes. |
| `ArcaFacturaService` y `ArcaSqlLock` | Coordinan emisión y recuperación, conservan la reserva y el pedido, verifican identidad e importes del comprobante y persisten CAE, vencimiento y QR. |
| `ArcaQr` y `FacturaImprimir.razor` | Generan y presentan el QR del comprobante fiscal. La impresión identifica el ambiente de homologación. |

Código en [`Services/Arca/`](../VideoCable.Infrastructure/Services/Arca), [Facturación mensual](../VideoCable.Web/Components/Pages/FacturacionMensual.razor) y [FacturaImprimir](../VideoCable.Web/Components/Pages/FacturaImprimir.razor).

## Emisión y recuperación

1. Una factura X se puede preparar como fiscal según emisor y receptor. Preparar guarda los datos fiscales, importes y ambiente. La solicitud de CAE se realiza desde la acción de autorización.
2. El servicio valida ambiente y punto de venta, serializa la emisión por CUIT y ambiente con un bloqueo SQL y persiste el número reservado y el pedido sin Token/Sign antes de enviar `FECAESolicitar`. Una respuesta aceptada se concilia y se guarda en la factura original.
3. Ante un resultado incierto, recuperá la misma factura con `FECompConsultar`. Si ARCA confirma que existe y los datos coinciden, el flujo vincula la autorización existente. Solo una ausencia concluyente con numeración libre habilita reenviar el mismo pedido. La consulta incierta o una discrepancia detienen el flujo. Un intento pendiente o incierto bloquea nuevas emisiones de esa empresa y ambiente hasta su recuperación.
4. Un rechazo concluyente permite revisar los datos y volver a preparar según el flujo existente. Para verificar un comprobante autorizado se usa la consulta, con revisión de importes y QR.

## Operación y límites

- Usá base, certificado, punto de venta y credenciales propios de cada ambiente. La comprobación de conexión utiliza WSAA y valida el punto de venta. Una prueba de CAE en homologación tiene su propio recorrido. [Guía operativa existente](ARCA-pruebas-y-produccion.md).
- Conservá el directorio persistente de Data Protection junto con el respaldo de la base. `Arca__DirectorioClaves` permite indicar una ubicación estable. En Windows se usa DPAPI, por lo que la identidad del proceso y el equipo importan para la recuperación. Conservá los PFX de respaldo en un almacenamiento seguro separado. [Configuración de arranque](../VideoCable.Web/Program.cs), [protección de secretos](../VideoCable.Infrastructure/Services/Arca/ArcaSecretos.cs).
- El umbral de identificación de consumidor final está codificado en `ArcaFiscalRules`. La guía anterior describe una política distinta. Consultá el [registro de reglas y pendientes](business-rules.md) y verificá la normativa y sus fechas de vigencia antes de proponer un cambio.
- El aviso mensual del sistema empieza al 80 % del acumulado proyectado y pide confirmación para continuar. Usa autorizaciones A/B/C por mes de emisión y ambiente. El flujo revisado cubre facturas de servicios. Las notas de crédito y débito quedan como trabajo futuro.

Referencias oficiales [WSAA](https://arca.gob.ar/ws/documentacion/wsaa.asp), [especificaciones WSFEv1 de homologación](https://www.arca.gob.ar/fe/ayuda/homologacion_externa.asp), [especificación del QR](https://www.arca.gob.ar/fe/qr/documentos/QRespecificaciones.pdf).

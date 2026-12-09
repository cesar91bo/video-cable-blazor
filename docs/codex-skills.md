# Configuración de Codex para Video Cable

## Selección verificada el 9 de diciembre de 2026

La base necesaria es [`AGENTS.md`](../AGENTS.md) con documentación versionada. Para la primera prueba externa, elegí una skill según la tarea. El catálogo `dotnet/skills` es del equipo .NET de Microsoft y tiene un manifiesto de marketplace para Codex. Las skills individuales usan `SKILL.md`. Los agentes específicos de GitHub Copilot y ciertas integraciones del host tienen otra compatibilidad. [Catálogo y compatibilidad de .NET](https://github.com/dotnet/skills#codex), [manifiesto para Codex](https://github.com/dotnet/skills/blob/main/.agents/plugins/marketplace.json).

| Skill | Función y beneficio para Video Cable | Compatibilidad con Codex | Prioridad y decisión | Fuente verificada |
| --- | --- | --- | --- | --- |
| `author-component` | Autoría de componentes y parámetros. Sirve para pantallas Razor y formularios en Clientes, Suscripciones y Facturación mensual. | Skill de `dotnet-blazor`, presente en el catálogo compatible. | Recomendable para un piloto de UI. Instalar individualmente con autorización. | [Microsoft .NET](https://github.com/dotnet/skills/blob/main/plugins/dotnet-blazor/skills/author-component/SKILL.md) |
| `optimizing-ef-core-queries` | Revisión de LINQ, carga de relaciones, proyección, seguimiento e índices. Aplicable a consultas de deuda, reportes y facturación. | Skill de `dotnet-data`, presente en el catálogo compatible. | Recomendable cuando haya una consulta lenta o costosa. Instalar individualmente con autorización. | [Microsoft .NET](https://github.com/dotnet/skills/blob/main/plugins/dotnet-data/skills/optimizing-ef-core-queries/SKILL.md) |
| `aspnet-core` | Guía ASP.NET Core para arquitectura, ciclo de vida, Blazor, datos, configuración, seguridad y pruebas. Aporta en una decisión transversal de `Program.cs` o en un cambio de autenticación. | Skill del catálogo de OpenAI para Codex. | Opcional. Usarla en un piloto transversal para evitar duplicar guías de Blazor y EF Core en la primera etapa. | [OpenAI](https://github.com/openai/skills/blob/main/skills/.curated/aspnet-core/SKILL.md) |
| `analyzing-dotnet-performance` | Orienta el diagnóstico con métricas y trazas cuando una operación de Blazor consume CPU, memoria o tiempo en exceso. | Skill de `dotnet-diag`. Algunas técnicas dependen de las herramientas diagnósticas disponibles en el host. | Opcional, bajo demanda durante un incidente reproducible. | [Microsoft .NET](https://github.com/dotnet/skills/blob/main/plugins/dotnet-diag/skills/analyzing-dotnet-performance/SKILL.md) |
| `security-threat-model` | Revisión defensiva de límites de confianza y controles en caja, emisión y gestión de certificados. | Skill del catálogo de OpenAI para Codex. | Opcional para una revisión de seguridad acotada y solicitada. | [OpenAI](https://github.com/openai/skills/blob/main/skills/.curated/security-threat-model/SKILL.md) |
| `migrate-xunit-to-xunit-v3` | Migra suites xUnit anteriores a v3. Sería útil al incorporar un proyecto con xUnit v2. | Skill de `dotnet-test-migration`. La skill es reutilizable en Codex. | Opcional, sin instalación en esta etapa. Los checks actuales son ejecutables propios y se pueden ampliar con una suite nueva v3. | [Microsoft .NET](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test-migration/skills/migrate-xunit-to-xunit-v3/SKILL.md) |

Para C# moderno, SOLID, refactorización, depuración funcional y revisión cotidiana, usar la [guía de desarrollo](development-guidelines.md) y las referencias enlazadas. Para SQL Server y migraciones, usar la [guía de datos](database.md). Para SOAP y certificados, consultar las fuentes de ARCA desde [la documentación de integración](arca-integration.md). Para crear pruebas, empezar por [la estrategia del repositorio](testing.md) y el [inicio oficial de xUnit v3](https://xunit.net/docs/getting-started/v3/getting-started).

## Qué conviene mantener como skill propia

| Trabajo | Decisión propuesta |
| --- | --- |
| Emisión y recuperación ARCA | **Crear `video-cable-arca`** cuando comience la siguiente tarea fiscal. El orden de diagnóstico, la conciliación y el control de duplicados son propios del producto. Borrador listo abajo. |
| Entidades EF Core, migraciones SQL y revisión de despliegue | **Evaluar `video-cable-migraciones`** si el flujo se repite. Su salida incluiría revisión de snapshot y SQL, tratamiento de históricos, prueba con SQL Server y plan de recuperación. La guía de datos cubre la primera etapa. |
| Nuevas funcionalidades Blazor y reglas de negocio | Usar `AGENTS.md`, las guías de arquitectura y negocio, y `author-component` si aporta a la tarea. Las decisiones comerciales viven en un solo documento. |
| Análisis y corrección de errores, pruebas y revisión previa a la entrega | Usar `AGENTS.md`, la guía de desarrollo y `docs/testing.md`. Incorporar herramientas o pasos especializados según el diagnóstico. |

### Borrador de `video-cable-arca`

Ruta propuesta `.agents/skills/video-cable-arca/SKILL.md`. La carpeta debe coincidir con `name`. El frontmatter YAML requiere `name` y `description`. Esta primera versión se puede usar como un solo archivo, con referencias a la documentación ya versionada. [Formato y descubrimiento](https://learn.chatgpt.com/docs/build-skills).

```markdown
---
name: video-cable-arca
description: Diagnostica o modifica certificados, autenticación WSAA, emisión WSFEv1 y recuperación de CAE en Video Cable. Usar ante rechazos, fallos de conexión fiscal o resultados de emisión inciertos.
---

# ARCA en Video Cable

1. Abrí `docs/arca-integration.md` desde la raíz. Confirmá el ambiente del comprobante y del intento. Identificá si la falla ocurre al abrir el certificado, obtener el ticket, verificar el punto de venta, solicitar CAE o persistir la respuesta.
2. Si hay un intento reservado, mantené la factura original y seguí la conciliación de `ArcaFacturaService`. Conservá la identidad fiscal y el contenido del pedido. Ante una consulta incierta o un resultado que difiere, detené el reenvío y registrá el estado verificable.
3. Si cambia el payload o la regla fiscal, cotejá el contrato oficial y ejercitá campos e importes con `ArcaChecks`. Incluí rechazo concluyente, respuesta incierta o recuperación según el comportamiento afectado.
4. Por defecto diagnosticá con SOAP simulado y datos ficticios. Para usar homologación, confirmá el ambiente y el alcance operativo. Para emitir en producción se requiere autorización explícita. Redactá Token/Sign, datos del receptor y material criptográfico al compartir evidencia.
```

## Instalación y configuración por etapas

1. Abrí un chat de Codex desde la raíz y pedí que identifique las instrucciones del proyecto y el comando de pruebas. Codex incorpora `AGENTS.md` desde la raíz hacia el directorio de trabajo y admite instrucciones más específicas en subdirectorios. [Instrucciones con AGENTS.md](https://learn.chatgpt.com/docs/agent-configuration/agents-md).
2. Para una skill externa, una vez autorizada, revisá `SKILL.md` y cualquier script, dependencia, permiso o MCP declarado. Registrá el commit revisado y el alcance de instalación. Pedí a `$skill-installer` instalar la skill individual desde su enlace. Para un equipo, conviene mantener una copia revisada en `.agents/skills/<nombre>/` con su procedencia y licencia. [Instalador de OpenAI](https://github.com/openai/skills/tree/main/skills/.system/skill-installer), [ubicaciones de skills en Codex](https://learn.chatgpt.com/docs/build-skills#where-codex-loads-local-skills).
3. Si se autoriza un plugin completo de .NET, el catálogo documenta `codex plugin marketplace add dotnet/skills` y `/plugins` para seleccionar el plugin desde `dotnet-agent-skills`. Es una opción para quien use la CLI compatible y necesite varias skills del mismo módulo. [Instrucciones para Codex CLI](https://github.com/dotnet/skills#codex).
4. Para activar la skill local, guardar el borrador en la ruta propuesta y verificar en un chat nuevo que aparezca con `$video-cable-arca`. Probar con un caso ficticio de timeout tras el envío y comprobar que recupera desde la factura original y propone la validación simulada. Para una skill externa, comparar el resultado con y sin ella en una tarea real acotada. Conservarla si reduce errores o mejora las comprobaciones de forma observable.

Esta entrega deja preparado `AGENTS.md`, las guías y el borrador. La activación de la skill propia y la instalación de recursos externos quedan como pasos del plan.

using System.Data;
using Microsoft.EntityFrameworkCore;
using VideoCable.Domain.Entities;
using VideoCable.Domain.Enums;
using VideoCable.Infrastructure.Data;
using VideoCable.Infrastructure.Services.Arca;

namespace VideoCable.Infrastructure.Services;

public sealed class CajaDiariaService(IDbContextFactory<AppDbContext> factory)
{
    internal static Task<ArcaSqlLock> BloquearOperacionesAsync(AppDbContext db) =>
        ArcaSqlLock.Adquirir(db, "CAJA-DIARIA", "Hay otra operación de caja en curso. Espere unos segundos y vuelva a intentar.");

    public async Task AbrirAsync(decimal montoInicial, string? observaciones)
    {
        if (montoInicial < 0)
            throw new InvalidOperationException("El monto inicial no puede ser negativo.");

        await using var db = await factory.CreateDbContextAsync();
        await using var bloqueo = await BloquearOperacionesAsync(db);
        if (await db.CajasDiarias.AnyAsync(x => x.Estado == EstadoCajaDiaria.Abierta))
            throw new InvalidOperationException("Ya existe una caja abierta.");

        var ahora = DateTime.Now;
        var caja = new CajaDiaria
        {
            FechaApertura = ahora,
            MontoInicial = montoInicial,
            Estado = EstadoCajaDiaria.Abierta,
            ObservacionesApertura = observaciones,
            CreatedAt = ahora
        };
        db.CajasDiarias.Add(caja);

        if (montoInicial > 0)
        {
            caja.Movimientos.Add(new MovimientoCaja
            {
                Tipo = TipoMovimientoCaja.Ajuste,
                Fecha = ahora,
                Monto = montoInicial,
                Concepto = "Monto inicial de caja",
                CreatedAt = ahora
            });
        }

        await db.SaveChangesAsync();
    }

    public async Task RegistrarMovimientoAsync(int cajaId, TipoMovimientoCaja tipo, decimal monto, string concepto)
    {
        if (tipo is not (TipoMovimientoCaja.Ingreso or TipoMovimientoCaja.Egreso or TipoMovimientoCaja.Ajuste))
            throw new InvalidOperationException("El tipo de movimiento manual no es válido.");
        if (monto <= 0)
            throw new InvalidOperationException("El monto debe ser mayor a cero.");
        if (string.IsNullOrWhiteSpace(concepto))
            throw new InvalidOperationException("El concepto es obligatorio.");

        await using var db = await factory.CreateDbContextAsync();
        await using var bloqueo = await BloquearOperacionesAsync(db);
        await ObtenerCajaAbiertaAsync(db, cajaId);

        var ahora = DateTime.Now;
        db.MovimientosCaja.Add(new MovimientoCaja
        {
            CajaDiariaId = cajaId,
            Tipo = tipo,
            Fecha = ahora,
            Monto = monto,
            Concepto = concepto.Trim(),
            CreatedAt = ahora
        });
        await db.SaveChangesAsync();
    }

    public async Task<decimal> CerrarAsync(int cajaId, decimal montoFinalInformado, string? observaciones)
    {
        if (montoFinalInformado < 0)
            throw new InvalidOperationException("El monto final informado no puede ser negativo.");

        await using var db = await factory.CreateDbContextAsync();
        await using var bloqueo = await BloquearOperacionesAsync(db);
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var caja = await ObtenerCajaAbiertaAsync(db, cajaId);
        var movimientos = await db.MovimientosCaja.AsNoTracking()
            .Where(x => x.CajaDiariaId == cajaId)
            .ToListAsync();

        var ahora = DateTime.Now;
        var montoSistema = CalcularMontoSistema(movimientos);
        var diferencia = montoFinalInformado - montoSistema;
        caja.FechaCierre = ahora;
        caja.MontoFinalInformado = montoFinalInformado;
        caja.MontoSistema = montoSistema;
        caja.Diferencia = diferencia;
        caja.ObservacionesCierre = observaciones;
        caja.Estado = EstadoCajaDiaria.Cerrada;
        caja.UpdatedAt = ahora;

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return diferencia;
    }

    public static decimal CalcularMontoSistema(IEnumerable<MovimientoCaja> movimientos) => movimientos
        .Where(x => !x.Anulado && !x.IsDeleted)
        .Sum(x => x.Tipo switch
        {
            TipoMovimientoCaja.Ingreso or TipoMovimientoCaja.Cobro or TipoMovimientoCaja.Ajuste => x.Monto,
            TipoMovimientoCaja.Egreso => -x.Monto,
            _ => 0m
        });

    private static async Task<CajaDiaria> ObtenerCajaAbiertaAsync(AppDbContext db, int cajaId) =>
        await db.CajasDiarias.SingleOrDefaultAsync(x => x.Id == cajaId && x.Estado == EstadoCajaDiaria.Abierta && !x.IsDeleted)
        ?? throw new InvalidOperationException("La caja seleccionada ya no está abierta. Verificá el estado de la caja antes de continuar.");
}

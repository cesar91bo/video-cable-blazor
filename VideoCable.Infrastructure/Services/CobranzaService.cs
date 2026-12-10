using System.Data;
using Microsoft.EntityFrameworkCore;
using VideoCable.Domain.Entities;
using VideoCable.Domain.Enums;
using VideoCable.Infrastructure.Data;
using VideoCable.Infrastructure.Services.Arca;

namespace VideoCable.Infrastructure.Services;

public sealed record CobroRegistrado(int PagoId, IReadOnlyList<int> FacturaIds);

public sealed class CobranzaService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<CobroRegistrado> RegistrarAsync(int clienteId, decimal monto, decimal deudaMostrada,
        MedioPagoTipo medio, string? referencia, string? observaciones, bool prepararFacturas, int? cajaEsperadaId = null)
    {
        if (monto <= 0 || decimal.Round(monto, 2) != monto)
            throw new InvalidOperationException("Ingrese un importe positivo con hasta dos decimales.");
        if (!Enum.IsDefined(medio)) throw new InvalidOperationException("Medio de pago no válido.");
        await using var db = await factory.CreateDbContextAsync();
        await using var bloqueo = await CajaDiariaService.BloquearOperacionesAsync(db);
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var caja = await db.CajasDiarias.FirstOrDefaultAsync(x => x.Estado == EstadoCajaDiaria.Abierta && !x.IsDeleted)
            ?? throw new InvalidOperationException("La caja diaria está cerrada. Abra Caja diaria antes de registrar el cobro.");
        if (cajaEsperadaId.HasValue && cajaEsperadaId != caja.Id)
            throw new InvalidOperationException("La caja cambió. Verificá la caja abierta antes de registrar el cobro.");
        var cliente = await db.Clientes.SingleAsync(x => x.Id == clienteId && !x.IsDeleted);
        var facturas = await db.Facturas.Include(x => x.PagoAplicaciones).Include(x => x.Items).Include(x => x.Empresa).Include(x => x.Cliente)
            .PendientesDeCobro()
            .Where(x => x.ClienteId == clienteId)
            .OrderBy(x => x.PeriodoAnio).ThenBy(x => x.PeriodoMes).ThenBy(x => x.Id).ToListAsync();
        var deuda = facturas.Sum(x => x.Total - x.PagoAplicaciones.Sum(p => p.MontoAplicado));
        if (deuda != deudaMostrada) throw new InvalidOperationException("El saldo cambió. Consulte nuevamente la deuda antes de registrar otro pago.");
        if (monto > deuda) throw new InvalidOperationException("El monto cobrado no puede superar la deuda actual.");
        var pago = new Pago { ClienteId = clienteId, CajaDiariaId = caja.Id, Fecha = DateTime.Now, Total = monto,
            Estado = EstadoPago.Registrado, Observaciones = observaciones, CreatedAt = DateTime.Now };
        pago.Detalles.Add(new PagoDetalle { MedioPago = medio, Monto = monto, Referencia = referencia });
        var restante = monto;
        var ids = new List<int>();
        foreach (var factura in facturas)
        {
            if (restante <= 0) break;
            var pagado = factura.PagoAplicaciones.Sum(x => x.MontoAplicado);
            var saldo = factura.Total - pagado;
            if (saldo <= 0) continue;
            if (prepararFacturas && factura.EstadoFiscal != EstadoFiscalFactura.Autorizada)
            {
                var intentoPendiente = await db.FacturasElectronicas.AnyAsync(x => x.FacturaId == factura.Id && x.NumeroSolicitado != null && x.Resultado != "R");
                if (!intentoPendiente) ArcaFiscalRules.Preparar(factura, DateTime.Today);
            }
            var aplicado = Math.Min(restante, saldo);
            pago.Aplicaciones.Add(new PagoAplicacion { FacturaId = factura.Id, MontoAplicado = aplicado });
            restante -= aplicado;
            factura.EstadoCobranza = pagado + aplicado >= factura.Total ? EstadoCobranzaFactura.Pagada : EstadoCobranzaFactura.Parcial;
            factura.UpdatedAt = DateTime.Now;
            ids.Add(factura.Id);
        }
        if (restante != 0) throw new InvalidOperationException("No se pudo aplicar el pago completo. Consulte nuevamente el saldo.");
        db.Pagos.Add(pago);
        db.MovimientosCaja.Add(new MovimientoCaja { CajaDiariaId = caja.Id, Tipo = TipoMovimientoCaja.Cobro, Fecha = DateTime.Now,
            Monto = monto, Concepto = $"Cobro cliente {cliente.Codigo} - {cliente.Nombre}", Pago = pago, CreatedAt = DateTime.Now });
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return new CobroRegistrado(pago.Id, ids);
    }
}

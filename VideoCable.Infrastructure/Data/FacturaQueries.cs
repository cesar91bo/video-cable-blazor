using VideoCable.Domain.Entities;
using VideoCable.Domain.Enums;

namespace VideoCable.Infrastructure.Data;

public static class FacturaQueries
{
    public static IQueryable<Factura> PendientesDeCobro(this IQueryable<Factura> facturas) => facturas.Where(x =>
        !x.IsDeleted && x.EstadoFiscal != EstadoFiscalFactura.Anulada &&
        (x.EstadoCobranza == EstadoCobranzaFactura.Pendiente || x.EstadoCobranza == EstadoCobranzaFactura.Parcial) &&
        x.Total > x.PagoAplicaciones.Sum(p => p.MontoAplicado));
}

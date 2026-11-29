namespace Warmth_API.Services;

// Constantes compartidas entre servicios. Usa siempre estas constantes, nunca el texto a mano
public static class ReglasNegocio
{
  // Envío
  public const decimal CostoEnvio = 99m;
  public const decimal UmbralEnvioGratis = 999m; // Subtotal >= 999 → envío gratis

  // Resumen del administrador
  public const int StockBajo = 5; // Stock <= 5

  // Roles
  public const string RolCliente = "Cliente";
  public const string RolAdministrador = "Administrador";

  // Estados del pedido
  public const string EstadoPendiente = "Pendiente";
  public const string EstadoPagado = "Pagado";
  public const string EstadoEnviado = "Enviado";
  public const string EstadoEntregado = "Entregado";
  public const string EstadoCancelado = "Cancelado";

  public static readonly string[] EstadosPedido =
    [EstadoPendiente, EstadoPagado, EstadoEnviado, EstadoEntregado, EstadoCancelado];

  // Métodos de pago (simulados)
  public static readonly string[] MetodosPago = ["Tarjeta", "Transferencia", "Pago contra entrega"];
}

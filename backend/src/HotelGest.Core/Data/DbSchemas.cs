namespace HotelGest.Core.Data;

/// <summary>
/// Nomes dos schemas SQL Server por módulo.
/// Alterar para "dbo" caso o grupo opte por um único schema partilhado.
/// </summary>
public static class DbSchemas
{
    public const string Auth = "auth";
    public const string Reservas = "reservas";
    public const string Public = "publico";
    public const string Rh = "rh";
    public const string Restaurante = "restaurante";
    public const string Housekeeping = "housekeeping";
}

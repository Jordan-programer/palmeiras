namespace HotelGest.Reservas.Services;

public interface INotificationService
{
    Task<string> EnviarAsync(string tipo, string destinatario, string idioma, Dictionary<string, string> dados, CancellationToken ct = default);
}

public sealed class SimulatedNotificationService : INotificationService
{
    private static readonly Dictionary<string, (string Pt, string En)> Templates = new()
    {
        ["confirmacao_reserva"] = (
            "Palmeiras Suite Hotel: A sua reserva {codigo} está confirmada para {entrada} a {saida}.",
            "Palmeiras Suite Hotel: Your reservation {codigo} is confirmed from {entrada} to {saida}."
        ),
        ["aviso_expiracao_sinal"] = (
            "Palmeiras Suite Hotel: A reserva pendente {codigo} expirou por falta de pagamento do sinal.",
            "Palmeiras Suite Hotel: Pending reservation {codigo} expired due to missing deposit payment."
        ),
        ["agradecimento_checkout"] = (
            "Palmeiras Suite Hotel: Obrigado pela sua estadia ({codigo}). Esperamos recebê-lo em breve.",
            "Palmeiras Suite Hotel: Thank you for staying with us ({codigo}). We hope to welcome you again soon."
        ),
    };

    public async Task<string> EnviarAsync(string tipo, string destinatario, string idioma, Dictionary<string, string> dados, CancellationToken ct = default)
    {
        var tpl = Templates.TryGetValue(tipo, out var found) ? found : (Pt: "{codigo}", En: "{codigo}");
        var msg = idioma == "en" ? tpl.En : tpl.Pt;
        foreach (var (k, v) in dados)
            msg = msg.Replace($"{{{k}}}", v);

        try
        {
            Directory.CreateDirectory("logs");
            var linha = $"[{DateTime.UtcNow:O}] [{tipo}] [{idioma}] -> {destinatario}: {msg}{Environment.NewLine}";
            await File.AppendAllTextAsync(Path.Combine("logs", "notificacoes.log"), linha, ct);
        }
        catch
        {
            // Ignora erro de disco em testes
        }
        return msg;
    }
}

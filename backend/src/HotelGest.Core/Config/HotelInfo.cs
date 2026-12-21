namespace HotelGest.Core.Config;

/// <summary>
/// Dados institucionais fictícios centralizados (único ponto de verdade).
/// </summary>
public static class HotelInfo
{
    public const string Nome = "Palmeiras Suite Hotel";
    public const string Subtitulo = "Talatona · Luanda Sul";
    public const string Morada = "Avenida Pedro de Castro Van-Dúnem Loy, Lote 14, Talatona, Luanda Sul, Angola";
    public const string Telefone = "+244 222 000 100";
    public const string TelefoneReservas = "+244 923 000 101";
    public const string Email = "reservas@palmeirassuite.ao";
    public const string EmailEventos = "eventos@palmeirassuite.ao";

    public static object ToApiResponse() => new
    {
        nome = Nome,
        subtitulo = Subtitulo,
        morada = Morada,
        telefone = Telefone,
        telefone_reservas = TelefoneReservas,
        email = Email,
        email_eventos = EmailEventos,
        coordenadas = new { lat = -8.9167, lng = 13.1833 },
        horario_checkin = "14:00",
        horario_checkout = "12:00",
        moeda = "AOA",
        simbolo_moeda = "Kz",
        redes_sociais = new
        {
            instagram = "https://instagram.com/palmeirassuite.exemplo",
            linkedin = "https://linkedin.com/company/palmeirassuite-exemplo",
            facebook = "https://facebook.com/palmeirassuite.exemplo"
        },
        espacos_gastronomia = new object[]
        {
            new
            {
                id = "atlantico",
                nome_pt = "Restaurante Atlântico & Miradouro",
                nome_en = "Atlântico & Miradouro Restaurant",
                tipo_pt = "Cozinha Internacional e Angolana Contemporânea",
                tipo_en = "International & Contemporary Angolan Cuisine",
                horario = "06:30 – 23:00",
                descricao_pt = "Produtos frescos da costa angolana preparados com técnica contemporânea, numa sala luminosa aberta para a brisa do Atlântico.",
                descricao_en = "Fresh catch from the Angolan coast prepared with contemporary technique in a sunlit dining room open to the Atlantic breeze.",
                imagem = "/img/restaurante-principal.jpg",
                brevemente = false
            },
            new
            {
                id = "kuro",
                nome_pt = "Kuro Sushi & Robata",
                nome_en = "Kuro Sushi & Robata",
                tipo_pt = "Gastronomia Japonesa",
                tipo_en = "Japanese Gastronomy",
                horario = "18:30 – 23:30",
                descricao_pt = "Balcão íntimo de sushi e grelha robata com peixe do dia, cortes seleccionados e carta cuidada de sakes e chás.",
                descricao_en = "Intimate sushi counter and robata grill featuring daily catch, selected cuts, and a curated list of sakes and teas.",
                imagem = "/img/restaurante-japones.jpg",
                brevemente = false
            },
            new
            {
                id = "cacau",
                nome_pt = "Jool Chocolate — Atelier",
                nome_en = "Jool Chocolate — Atelier",
                tipo_pt = "Chocolataria Artesanal & Pastelaria Fina",
                tipo_en = "Artisanal Chocolates & Fine Pastry",
                horario = "10:00 – 20:00",
                descricao_pt = "Cacau de origem africana trabalhado em bombons, tabletes e sobremesas de autor para saborear no terraço.",
                descricao_en = "African single-origin cocoa crafted into pralines, bars, and signature pastries to enjoy on the terrace.",
                imagem = "/img/jool/JoolPicture.webp",
                brevemente = false
            }
        }
    };
}

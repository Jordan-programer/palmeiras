using HotelGest.Auth.Data;
using HotelGest.Auth.Entities;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;
using HotelGest.Reservas.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        var authDb = services.GetRequiredService<AuthDbContext>();
        var resDb = services.GetRequiredService<ReservasDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher<Utilizador>>();

        await SeedAuthAsync(authDb, hasher, ct);
        await SeedReservasAsync(resDb, ct);
    }

    private static async Task SeedAuthAsync(AuthDbContext db, IPasswordHasher<Utilizador> hasher, CancellationToken ct)
    {
        var perfisDef = new (string Nome, string Modulo)[]
        {
            ("administrador", "admin"),
            ("recepcionista", "reservas"),
            ("gestor", "reservas"),
            ("empregado_mesa", "restaurante"),
            ("cozinha", "restaurante"),
            ("governanta", "housekeeping"),
            ("limpeza", "housekeeping"),
            ("tecnico_manutencao", "housekeeping"),
            ("gestor_rh", "rh-financeiro"),
            ("contabilista", "rh-financeiro"),
        };

        foreach (var (nome, modulo) in perfisDef)
        {
            if (!await db.Perfis.AnyAsync(p => p.Nome == nome, ct))
                db.Perfis.Add(new Perfil { Nome = nome, ModuloAcesso = modulo });
        }
        await db.SaveChangesAsync(ct);

        if (!await db.Funcionarios.AnyAsync(ct))
        {
            db.Funcionarios.AddRange(
                new Funcionario { Nome = "Administrador Sistema", Email = "admin@palmeirassuite.ao", Estado = "activo" },
                new Funcionario { Nome = "Helena Manuel", Email = "helena.manuel@palmeirassuite.ao", Estado = "activo" },
                new Funcionario { Nome = "Carlos Baptista", Email = "carlos.baptista@palmeirassuite.ao", Estado = "activo" },
                new Funcionario { Nome = "Mateus Silva", Email = "mateus.silva@palmeirassuite.ao", Estado = "activo" }
            );
            await db.SaveChangesAsync(ct);
        }

        var funcionarios = await db.Funcionarios.OrderBy(f => f.IdFuncionario).ToListAsync(ct);
        var perfis = await db.Perfis.ToDictionaryAsync(p => p.Nome, ct);

        var usuariosDef = new (string Username, string Password, string Perfil, int? FuncIdx)[]
        {
            ("admin", "admin123", "administrador", 0),
            ("recepcao1", "recepcao123", "recepcionista", 1),
            ("gestor1", "gestor123", "gestor", 2),
            ("mesa1", "mesa123", "empregado_mesa", 3),
            ("cozinha1", "cozinha123", "cozinha", null),
            ("governanta1", "governanta123", "governanta", null),
            ("limpeza1", "limpeza123", "limpeza", null),
            ("manutencao1", "manutencao123", "tecnico_manutencao", null),
            ("rh1", "rh123456", "gestor_rh", null),
            ("contabilista1", "contabilista123", "contabilista", null),
        };

        foreach (var (username, password, perfilNome, funcIdx) in usuariosDef)
        {
            if (await db.Utilizadores.AnyAsync(u => u.Username == username, ct))
                continue;

            var user = new Utilizador
            {
                Username = username,
                IdPerfil = perfis[perfilNome].IdPerfil,
                IdFuncionario = funcIdx.HasValue && funcIdx.Value < funcionarios.Count
                    ? funcionarios[funcIdx.Value].IdFuncionario
                    : null,
                Activo = true
            };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Utilizadores.Add(user);
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedReservasAsync(ReservasDbContext db, CancellationToken ct)
    {
        // 1. Configurações
        foreach (var (chave, valor, desc, tipo) in ConfigService.Defaults)
        {
            if (!await db.Configuracoes.AnyAsync(c => c.Chave == chave, ct))
                db.Configuracoes.Add(new ConfiguracaoHotel { Chave = chave, Valor = valor, Descricao = desc, Tipo = tipo });
        }
        await db.SaveChangesAsync(ct);

        // 2. Comodidades (Secção 14.2)
        if (!await db.Comodidades.AnyAsync(ct))
        {
            db.Comodidades.AddRange(
                new Comodidade { Codigo = "ar_condicionado", NomePt = "Ar condicionado", NomeEn = "Air conditioning", Categoria = "conforto" },
                new Comodidade { Codigo = "isolamento_acustico", NomePt = "Paredes com isolamento acústico", NomeEn = "Soundproof walls", Categoria = "conforto" },
                new Comodidade { Codigo = "tv_cabo", NomePt = "TV por cabo", NomeEn = "Cable TV", Categoria = "tecnologia" },
                new Comodidade { Codigo = "minibar", NomePt = "Minibar", NomeEn = "Minibar", Categoria = "cozinha" },
                new Comodidade { Codigo = "chaleira_cafe_cha", NomePt = "Chaleira e café/chá", NomeEn = "Kettle and tea/coffee maker", Categoria = "cozinha" },
                new Comodidade { Codigo = "frigorifico", NomePt = "Frigorífico", NomeEn = "Refrigerator", Categoria = "cozinha" },
                new Comodidade { Codigo = "micro_ondas", NomePt = "Micro-ondas", NomeEn = "Microwave", Categoria = "cozinha" },
                new Comodidade { Codigo = "utensilios_cozinha", NomePt = "Utensílios de cozinha", NomeEn = "Kitchenware", Categoria = "cozinha" },
                new Comodidade { Codigo = "duche_walk_in", NomePt = "Duche walk-in", NomeEn = "Walk-in shower", Categoria = "conforto" },
                new Comodidade { Codigo = "bide", NomePt = "Bidé", NomeEn = "Bidet", Categoria = "conforto" },
                new Comodidade { Codigo = "entrada_privativa", NomePt = "Entrada privativa", NomeEn = "Private entrance", Categoria = "acesso" },
                new Comodidade { Codigo = "varanda", NomePt = "Varanda", NomeEn = "Balcony", Categoria = "vista" },
                new Comodidade { Codigo = "jacuzzi", NomePt = "Jacuzzi", NomeEn = "Hot tub / Jacuzzi", Categoria = "conforto" },
                new Comodidade { Codigo = "acesso_lounge_executivo", NomePt = "Acesso ao lounge executivo", NomeEn = "Executive lounge access", Categoria = "acesso" },
                new Comodidade { Codigo = "vista_piscina", NomePt = "Vista para a piscina", NomeEn = "Pool view", Categoria = "vista" },
                new Comodidade { Codigo = "vista_jardim", NomePt = "Vista para o jardim", NomeEn = "Garden view", Categoria = "vista" }
            );
            await db.SaveChangesAsync(ct);
        }

        // 6. Produtos Jool Chocolate (Secção 15.3)
        if (!await db.JoolProdutos.AnyAsync(ct))
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            db.JoolProdutos.AddRange(
                new JoolProduto { Categoria = "caixa", NomePt = "Caixa Essencial 9 Pralinas", NomeEn = "Essential 9 Pralines Box", DescricaoPt = "Selecção de 9 pralinas artesanais com avelã tostada, flor de sal e cacau de São Tomé.", DescricaoEn = "Selection of 9 artisanal pralines with roasted hazelnut, sea salt and São Tomé cocoa.", NPecas = 9, Preco = 14000m, Imagem = "/img/jool/ChocolateBoxes.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Caixa Atelier 16 Peças", NomeEn = "Atelier 16 Pieces Box", DescricaoPt = "Ganaches de maracujá, café angolano, caramelo salgado e trufas negras.", DescricaoEn = "Passionfruit, Angolan coffee, salted caramel ganaches and dark truffles.", NPecas = 16, Preco = 24000m, Imagem = "/img/jool/ChocolateBoxes.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Grande Sortido 24 Peças", NomeEn = "Grand Assortment 24 Pieces", DescricaoPt = "O sortido completo do atelier em 24 criações de chocolate negro, leite e branco.", DescricaoEn = "The complete atelier assortment in 24 dark, milk and white chocolate creations.", NPecas = 24, Preco = 36000m, Imagem = "/img/jool/ChocolateBoxes.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Trufas de Cacau Puro (9 peças)", NomeEn = "Pure Cocoa Truffles (9 pieces)", DescricaoPt = "Trufas sedosas 72% cacau envoltas em pó de cacau torrado.", DescricaoEn = "Silky 72% cocoa truffles dusted with roasted cocoa powder.", NPecas = 9, Preco = 16000m, Imagem = "/img/jool/JoolPicture.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Ganaches de Frutos Tropicais (16 peças)", NomeEn = "Tropical Fruit Ganaches (16 pieces)", DescricaoPt = "Manga, múcua, maracujá e limão em cobertura de chocolate fino.", DescricaoEn = "Mango, baobab, passionfruit and lime coated in fine chocolate.", NPecas = 16, Preco = 26000m, Imagem = "/img/jool/JoolPicture.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Colecção Celebração Dourada", NomeEn = "Golden Celebration Collection", DescricaoPt = "Caixa de assinatura com fita dourada e 24 bombons seleccionados.", DescricaoEn = "Signature gift box with gold ribbon and 24 selected bonbons.", NPecas = 24, Preco = 45000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Colecção Executivo Luanda", NomeEn = "Luanda Executive Collection", DescricaoPt = "Presente institucional com 16 peças e tablete de origem única.", DescricaoEn = "Corporate gift featuring 16 pieces and a single-origin bar.", NPecas = 17, Preco = 38000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Colecção Agradecimento (12 peças)", NomeEn = "Thank You Collection (12 pieces)", DescricaoPt = "Sortido delicado pensado para ofertas e ocasiões especiais.", DescricaoEn = "Delicate assortment crafted for thoughtful gifting.", NPecas = 12, Preco = 21000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Cofre Supremo Palmeiras (32 peças)", NomeEn = "Palmeiras Supreme Coffer (32 pieces)", DescricaoPt = "Apresentação de gala em dois níveis com as melhores criações Jool.", DescricaoEn = "Two-tier presentation box with Jool's finest creations.", NPecas = 32, Preco = 65000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "sazonal", NomePt = "Edição Atlântico & Flor de Sal", NomeEn = "Atlantic & Sea Salt Edition", DescricaoPt = "Caramelo líquido com flor de sal do Namibe em chocolate 70%.", DescricaoEn = "Liquid caramel with Namibe sea salt in 70% dark chocolate.", NPecas = 12, Preco = 28000m, Imagem = "/img/jool/SeasonalSpecials.webp", Activo = true, DisponivelAte = hoje.AddDays(60) },
                new JoolProduto { Categoria = "sazonal", NomePt = "Edição Café do Kwanza Sul", NomeEn = "Kwanza Sul Coffee Edition", DescricaoPt = "Infusão de arábica angolano e cardamomo em ganache cremosa.", DescricaoEn = "Angolan arabica and cardamom infusion in creamy ganache.", NPecas = 12, Preco = 29000m, Imagem = "/img/jool/SeasonalSpecials.webp", Activo = true, DisponivelAte = hoje.AddDays(45) },
                new JoolProduto { Categoria = "sazonal", NomePt = "Edição Cacau Selvagem 80%", NomeEn = "Wild Cocoa 80% Edition", DescricaoPt = "Colheita limitada de cacau intenso com notas de frutos vermelhos.", DescricaoEn = "Limited harvest of intense cocoa with red berry notes.", NPecas = 9, Preco = 19500m, Imagem = "/img/jool/SeasonalSpecials.webp", Activo = true, DisponivelAte = hoje.AddDays(30) }
            );
            await db.SaveChangesAsync(ct);
        }

        // 7. Salas de Reuniões e Eventos (Secções 15.5 & 16.2 — valores exactos de RoomCapacity.png)
        if (!await db.EventoSalas.AnyAsync(ct))
        {
            EventoSala MakeSala(string nome, decimal areaM2, string descPt, string descEn, string img, params (string Formato, int Cap)[] caps) => new()
            {
                Nome = nome,
                AreaM2 = areaM2,
                DescricaoPt = descPt,
                DescricaoEn = descEn,
                Imagem = img,
                Activo = true,
                Capacidades = caps.Select(c => new EventoSalaCapacidade { Formato = c.Formato, Capacidade = c.Cap }).ToList()
            };

            db.EventoSalas.AddRange(
                MakeSala("Tokyo", 75m, "Sala modular luminosa para reuniões executivas, workshops e recepções íntimas.", "Bright modular room for executive meetings, workshops and intimate receptions.", "/img/meeting/AV&TechnicalServices.png",
                    ("teatro", 40), ("em_u", 25), ("escola", 20), ("cocktail", 45), ("banquete", 40)),
                MakeSala("Paris", 78m, "Espaço versátil com luz natural e equipamento audiovisual integrado.", "Versatile space with natural daylight and integrated audiovisual equipment.", "/img/meeting/EventPlanning&Coordination.png",
                    ("teatro", 40), ("em_u", 25), ("escola", 20), ("cocktail", 45), ("banquete", 40)),
                MakeSala("Luanda", 75m, "Sala contemporânea concebida para sessões de trabalho, apresentações e encontros empresariais.", "Contemporary room designed for working sessions, briefings and corporate gatherings.", "/img/meeting/CorporatePackages.png",
                    ("teatro", 40), ("em_u", 25), ("escola", 20), ("cocktail", 45), ("banquete", 40)),
                MakeSala("New York", 75m, "Ambiente executivo com isolamento acústico e ligação directa ao foyer de eventos.", "Executive setting with acoustic insulation and direct access to the events foyer.", "/img/meeting/CREATEMOMENTSTHATINSPIRE2.png",
                    ("teatro", 40), ("em_u", 25), ("escola", 20), ("cocktail", 45), ("banquete", 40)),
                MakeSala("Lisbon", 153m, "Sala ampla resultante da união modular, ideal para conferências médias e jantares.", "Spacious modular-combined room ideal for mid-size conferences and dinners.", "/img/meeting/Catering&CulinaryDesign.png",
                    ("teatro", 130), ("em_u", 40), ("escola", 45), ("cocktail", 88), ("banquete", 70)),
                MakeSala("Shanghai", 153m, "Espaço amplo para seminários, formações corporativas e lançamentos de marca.", "Generous space for seminars, corporate training and brand launches.", "/img/meeting/VenueStyling&D%C3%A9cor.png",
                    ("teatro", 130), ("em_u", 40), ("escola", 45), ("cocktail", 88), ("banquete", 70)),
                MakeSala("London", 230m, "Grande salão para congressos, fóruns empresariais e recepções de gala.", "Grand hall for congresses, corporate forums and gala receptions.", "/img/meeting/CREATEMOMENTSTHATINSPIRE.png",
                    ("teatro", 200), ("em_u", 55), ("escola", 54), ("cocktail", 125), ("banquete", 100)),
                MakeSala("Beirut", 306m, "O maior salão do hotel (306 m²), preparado para convenções até 290 lugares em plateia ou banquetes até 220 convidados com palco.", "The hotel's largest ballroom (306 m²), accommodating up to 290 theatre guests or 220 banquet guests with stage.", "/img/meeting/CREATEMOMENTSTHATINSPIRE.png",
                    ("teatro", 290), ("em_u", 90), ("escola", 80), ("cocktail", 200), ("banquete", 220)),
                MakeSala("VIP room", 30m, "Sala privativa de conselho para reuniões reservadas até 12 participantes.", "Private boardroom for confidential meetings up to 12 guests.", "/img/meeting/CorporatePackages.png",
                    ("em_u", 12)),
                MakeSala("Esplanada Lounge", 130m, "Terraço panorâmico ao ar livre para cocktails ao entardecer, casamentos e eventos sociais.", "Open-air panoramic terrace for sunset cocktails, weddings and social celebrations.", "/img/meeting/1764849181.2469.jpg",
                    ("teatro", 26), ("em_u", 26), ("escola", 26), ("cocktail", 130), ("banquete", 90))
            );
            await db.SaveChangesAsync(ct);
        }

        // 3. Tipos de quarto & Tarifas (Secção 14.3)
        if (!await db.TiposQuarto.AnyAsync(ct))
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            var inicioAno = new DateOnly(hoje.Year, 1, 1);
            var fimBaixa = new DateOnly(hoje.Year, 5, 31);
            var inicioAlta = new DateOnly(hoje.Year, 6, 1);
            var fimAno = new DateOnly(hoje.Year + 1, 12, 31);

            var coms = await db.Comodidades.ToDictionaryAsync(c => c.Codigo, ct);

            void AddTipo(
                string nome, string desc, int cap, int maxHosp, decimal area, int quartosDormir, int casasBanho,
                string camasJson, int camasSofa, string vista, bool entradaPriv, bool varanda, bool jacuzzi,
                bool lounge, bool salaEstar, bool salaJantar, bool kitchenette,
                string[] codigosCom, string[] galeria, decimal baixa, decimal alta)
            {
                var tipo = new TipoQuarto
                {
                    Designacao = nome,
                    Descricao = desc,
                    Capacidade = cap,
                    MaxHospedes = maxHosp,
                    AreaM2 = area,
                    NQuartosDormir = quartosDormir,
                    NCasasBanho = casasBanho,
                    CamasJson = camasJson,
                    CamasSofa = camasSofa,
                    Vista = vista,
                    EntradaPrivativa = entradaPriv,
                    Varanda = varanda,
                    Jacuzzi = jacuzzi,
                    AcessoLoungeExecutivo = lounge,
                    SalaEstar = salaEstar,
                    SalaJantar = salaJantar,
                    Kitchenette = kitchenette,
                    Comodidades = string.Join(", ", codigosCom.Where(coms.ContainsKey).Select(k => coms[k].NomePt)),
                    Imagem = galeria[0],
                    GaleriaJson = System.Text.Json.JsonSerializer.Serialize(galeria),
                    Activo = true
                };
                tipo.Tarifas.Add(new Tarifa { PrecoNoite = baixa, DataInicio = inicioAno, DataFim = fimBaixa, Epoca = "baixa" });
                tipo.Tarifas.Add(new Tarifa { PrecoNoite = alta, DataInicio = inicioAlta, DataFim = fimAno, Epoca = "alta" });
                var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (var idx = 0; idx < galeria.Length; idx++)
                {
                    var imgPath = galeria[idx];
                    if (!seenPaths.Add(imgPath)) continue;
                    var hashBytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(imgPath));
                    var hashHex = Convert.ToHexString(hashBytes).ToLowerInvariant();
                    tipo.Fotos.Add(new TipoQuartoFoto
                    {
                        Caminho = imgPath,
                        LegendaPt = $"{nome} — Fotografia {idx + 1}",
                        LegendaEn = $"{nome} — Photo {idx + 1}",
                        Categoria = idx == 0 ? "quarto" : "outra",
                        Ordem = idx,
                        Principal = idx == 0,
                        HashConteudo = hashHex
                    });
                }
                foreach (var cod in codigosCom)
                {
                    if (coms.TryGetValue(cod, out var c))
                        tipo.TipoQuartoComodidades.Add(new TipoQuartoComodidade { Comodidade = c });
                }
                db.TiposQuarto.Add(tipo);
            }

            AddTipo(
                "Standard Twin Suite",
                "Suíte de 30 m² com 1 quarto de dormir (2 camas twin), casa de banho com duche walk-in e bidé, kitchenette equipada, entrada privativa e vista para a piscina e jardim.",
                2, 2, 30.0m, 1, 1,
                """[{"quarto":1,"camas":[{"tipo":"twin","qtd":2}]}]""",
                0, "piscina", true, false, false, false, true, false, true,
                ["ar_condicionado", "isolamento_acustico", "tv_cabo", "minibar", "chaleira_cafe_cha", "frigorifico", "micro_ondas", "utensilios_cozinha", "duche_walk_in", "bide", "entrada_privativa", "vista_piscina", "vista_jardim"],
                [
                    "/img/quartos/StandardTwinSuite/1761219097.6093.jpg",
                    "/img/quartos/StandardTwinSuite/1761219097.8789.jpg",
                    "/img/quartos/StandardTwinSuite/1761219097.9549.jpg",
                    "/img/quartos/StandardTwinSuite/1761219098.0529.jpg",
                    "/img/quartos/StandardTwinSuite/1761219098.1433.jpg",
                    "/img/quartos/StandardTwinSuite/1761219098.6817.jpg"
                ],
                70000m, 90000m);

            AddTipo(
                "Standard Suite",
                "Suíte de 30 m² com sala de estar, quarto separado com cama queen, casa de banho com duche walk-in e bidé, kitchenette, entrada privativa e vista para a piscina e jardim.",
                2, 2, 30.0m, 1, 1,
                """[{"quarto":1,"camas":[{"tipo":"queen","qtd":1}]}]""",
                0, "piscina", true, false, false, false, true, false, true,
                ["ar_condicionado", "isolamento_acustico", "tv_cabo", "minibar", "chaleira_cafe_cha", "frigorifico", "micro_ondas", "utensilios_cozinha", "duche_walk_in", "bide", "entrada_privativa", "vista_piscina", "vista_jardim"],
                [
                    "/img/quartos/StandardSuite/1761220268.6765.jpg",
                    "/img/quartos/StandardSuite/1761220268.5211.jpg",
                    "/img/quartos/StandardSuite/1761220268.7546.jpg",
                    "/img/quartos/StandardSuite/1761220268.8198.jpg",
                    "/img/quartos/StandardSuite/1761220268.897.jpg"
                ],
                75000m, 98000m);

            AddTipo(
                "Junior Suite",
                "Suíte ampla de 45 m² com 2 quartos de dormir (2 camas twin e 1 cama queen), 2 casas de banho, zona de estar e de refeições e vista panorâmica.",
                4, 4, 45.0m, 2, 2,
                """[{"quarto":1,"camas":[{"tipo":"twin","qtd":2}]},{"quarto":2,"camas":[{"tipo":"queen","qtd":1}]}]""",
                0, "atlantico", false, false, false, false, true, true, false,
                ["ar_condicionado", "isolamento_acustico", "tv_cabo", "minibar", "chaleira_cafe_cha", "duche_walk_in"],
                [
                    "/img/quartos/JuniorSuite/1761219339.3255.jpg",
                    "/img/quartos/JuniorSuite/1761219339.511.jpg",
                    "/img/quartos/JuniorSuite/1761219339.6619.jpg",
                    "/img/quartos/JuniorSuite/1761219339.7423.jpg",
                    "/img/quartos/JuniorSuite/1761219339.8266.jpg"
                ],
                140000m, 180000m);

            AddTipo(
                "Executive Suite",
                "Suíte executiva de 45 m² com 2 quartos de dormir (2 camas twin e 1 cama queen), 2 casas de banho, sala de estar e sala de jantar separadas.",
                4, 4, 45.0m, 2, 2,
                """[{"quarto":1,"camas":[{"tipo":"twin","qtd":2}]},{"quarto":2,"camas":[{"tipo":"queen","qtd":1}]}]""",
                0, "cidade", false, false, false, true, true, true, false,
                ["ar_condicionado", "isolamento_acustico", "tv_cabo", "minibar", "chaleira_cafe_cha", "duche_walk_in", "acesso_lounge_executivo"],
                [
                    "/img/quartos/ExecSuite/1761219853.8235.jpg",
                    "/img/quartos/ExecSuite/1761219854.0361.jpg",
                    "/img/quartos/ExecSuite/1761219854.1502.jpg",
                    "/img/quartos/ExecSuite/1761219854.2285.jpg",
                    "/img/quartos/ExecSuite/1761219854.3305.jpg",
                    "/img/quartos/ExecSuite/1761219854.6717.jpg",
                    "/img/quartos/ExecSuite/1761219854.7786.jpg"
                ],
                160000m, 205000m);

            AddTipo(
                "Premium Suite",
                "Suíte de 45 m² com 2 quartos de dormir (2 camas twin e 1 cama king), 2 casas de banho, varanda privativa e salas de estar e jantar.",
                4, 4, 45.0m, 2, 2,
                """[{"quarto":1,"camas":[{"tipo":"twin","qtd":2}]},{"quarto":2,"camas":[{"tipo":"king","qtd":1}]}]""",
                0, "atlantico", false, true, false, false, true, true, false,
                ["ar_condicionado", "isolamento_acustico", "tv_cabo", "minibar", "chaleira_cafe_cha", "duche_walk_in", "varanda"],
                [
                    "/img/quartos/PremiumSuite/1761219948.9826.jpg",
                    "/img/quartos/PremiumSuite/1761219949.0825.jpg",
                    "/img/quartos/PremiumSuite/1761219949.2386.jpg",
                    "/img/quartos/PremiumSuite/1761219949.3211.jpg",
                    "/img/quartos/PremiumSuite/1761219949.4017.jpg",
                    "/img/quartos/PremiumSuite/1761219949.8281.jpg",
                    "/img/quartos/PremiumSuite/1761219949.9072.jpg",
                    "/img/quartos/PremiumSuite/1761219949.9981.jpg"
                ],
                190000m, 240000m);

            AddTipo(
                "Deluxe Suite",
                "Suíte de assinatura de 45 m² com 2 quartos (2 camas twin e 1 cama queen), 3 sofás-cama na sala, 2 casas de banho, jacuzzi, varanda e acesso ao lounge executivo.",
                4, 7, 45.0m, 2, 2,
                """[{"quarto":1,"camas":[{"tipo":"twin","qtd":2}]},{"quarto":2,"camas":[{"tipo":"queen","qtd":1}]}]""",
                3, "atlantico", false, true, true, true, true, true, false,
                ["ar_condicionado", "isolamento_acustico", "tv_cabo", "minibar", "chaleira_cafe_cha", "duche_walk_in", "varanda", "jacuzzi", "acesso_lounge_executivo"],
                [
                    "/img/quartos/DeluxeSuite/1761220089.2209.jpg",
                    "/img/quartos/DeluxeSuite/1761220089.5205.jpg",
                    "/img/quartos/DeluxeSuite/1761220089.6473.jpg",
                    "/img/quartos/DeluxeSuite/1761220089.7502.jpg",
                    "/img/quartos/DeluxeSuite/1761220089.8598.jpg",
                    "/img/quartos/DeluxeSuite/1761220090.1821.jpg",
                    "/img/quartos/DeluxeSuite/1761220090.3526.jpg",
                    "/img/quartos/DeluxeSuite/1761220090.48.jpg"
                ],
                240000m, 300000m);

            await db.SaveChangesAsync(ct);
        }

        // 4. 36 Quartos distribuídos conforme Secção 14.4
        if (!await db.Quartos.AnyAsync(ct))
        {
            var tipos = await db.TiposQuarto.ToDictionaryAsync(t => t.Designacao, ct);

            void AddPiso(int andar, params (string TipoNome, int Qtd)[] grupos)
            {
                var seq = 1;
                foreach (var (tipoNome, qtd) in grupos)
                {
                    var idTipo = tipos[tipoNome].IdTipo;
                    for (var i = 0; i < qtd; i++)
                    {
                        var num = $"{andar}{seq:D2}";
                        var manut = andar == 6 && seq == 3;
                        db.Quartos.Add(new Quarto
                        {
                            Numero = num,
                            Andar = andar,
                            IdTipo = idTipo,
                            Estado = manut ? "manutencao" : "livre",
                            MotivoBloqueio = manut ? "Revisão preventiva do jacuzzi" : null,
                            BloqueadoAte = manut ? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2) : null
                        });
                        seq++;
                    }
                }
            }

            AddPiso(1, ("Standard Twin Suite", 4), ("Standard Suite", 5)); // 9 quartos
            AddPiso(2, ("Standard Twin Suite", 4), ("Standard Suite", 5)); // 9 quartos (total 8 + 10)
            AddPiso(3, ("Junior Suite", 6));
            AddPiso(4, ("Executive Suite", 5));
            AddPiso(5, ("Premium Suite", 4));
            AddPiso(6, ("Deluxe Suite", 3));
            await db.SaveChangesAsync(ct);
        }

        // 4. 15 Clientes fictícios
        if (!await db.Clientes.AnyAsync(ct))
        {
            var clientesDef = new (string Nome, string TipoDoc, string Bi, string Nac, string Tel, string Email)[]
            {
                ("João Pedro Domingos", "BI", "004512890LA041", "Angola", "+244 923 410 101", "joao.domingos@exemplo.ao"),
                ("Ana Beatriz Fernandes", "BI", "005623901LA042", "Angola", "+244 924 520 102", "ana.fernandes@exemplo.ao"),
                ("Miguel António Costa", "Passaporte", "N8923410", "Portugal", "+351 912 345 678", "miguel.costa@exemplo.pt"),
                ("Sofia Isabel Neto", "BI", "003491820LA040", "Angola", "+244 923 630 103", "sofia.neto@exemplo.ao"),
                ("Ricardo Tavares Mendes", "Passaporte", "BR4419201", "Brasil", "+55 11 98765 4321", "ricardo.mendes@exemplo.br"),
                ("Carla Patrícia Teixeira", "BI", "006712340LA045", "Angola", "+244 921 740 104", "carla.teixeira@exemplo.ao"),
                ("David Sebastião Lopes", "BI", "002938475LA039", "Angola", "+244 923 850 105", "david.lopes@exemplo.ao"),
                ("Claire Marie Dubois", "Passaporte", "FR9910283", "França", "+33 6 12 34 56 78", "claire.dubois@exemplo.fr"),
                ("Nuno Rafael Sousa", "BI", "007182934LA047", "Angola", "+244 922 960 106", "nuno.sousa@exemplo.ao"),
                ("Elena Martins Rodrigues", "Passaporte", "ES7738291", "Espanha", "+34 611 223 344", "elena.rodrigues@exemplo.es"),
                ("Paulo Jorge Mateus", "BI", "001827364LA038", "Angola", "+244 923 111 222", "paulo.mateus@exemplo.ao"),
                ("Teresa Cristina Almeida", "BI", "008291034LA048", "Angola", "+244 924 222 333", "teresa.almeida@exemplo.ao"),
                ("Samuel Kiala Baptista", "BI", "009182736LA049", "Angola", "+244 925 333 444", "samuel.baptista@exemplo.ao"),
                ("Laura Gonçalves Ribeiro", "Passaporte", "PT5544332", "Portugal", "+351 961 234 567", "laura.ribeiro@exemplo.pt"),
                ("Henrique Eduardo Silva", "BI", "004910293LA044", "Angola", "+244 923 444 555", "henrique.silva@exemplo.ao"),
            };

            foreach (var (nome, tdoc, bi, nac, tel, email) in clientesDef)
            {
                db.Clientes.Add(new Cliente
                {
                    Nome = nome,
                    TipoDocumento = tdoc,
                    BiPassaporte = bi,
                    Nacionalidade = nac,
                    DataNascimento = new DateOnly(1988, 5, 14),
                    Telefone = tel,
                    Email = email,
                    CidadeResidencia = nac == "Angola" ? "Luanda" : "Lisboa",
                    PaisResidencia = nac,
                    DataRegisto = DateTime.UtcNow.AddDays(-10),
                    Activo = true
                });
            }
            await db.SaveChangesAsync(ct);
        }

        // 5. Reservas de exemplo cobrindo todos os estados
        if (!await db.Reservas.AnyAsync(ct))
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            var clientes = await db.Clientes.OrderBy(c => c.IdCliente).ToListAsync(ct);
            var quartos = await db.Quartos.Include(q => q.TipoQuarto).OrderBy(q => q.IdQuarto).ToListAsync(ct);

            db.ContadoresCodigo.Add(new ContadorCodigo { Prefixo = "PSH", Ano = hoje.Year, Ultimo = 7 });

            var r1 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0001",
                IdCliente = clientes[0].IdCliente,
                IdQuarto = quartos[0].IdQuarto,
                DataEntrada = hoje.AddDays(3),
                DataSaida = hoje.AddDays(6),
                NHospedes = 2,
                NAdultos = 2,
                NCriancas = 0,
                Estado = "pendente",
                Origem = "site",
                ValorTotal = 255000m,
                DataCriacao = DateTime.UtcNow.AddHours(-2),
                ExpiraEm = DateTime.UtcNow.AddHours(22),
                AceitePolitica = true,
                AceiteDados = true,
                MetodoSinal = "transferencia",
                PedidosEspeciais = "Andar alto com vista mar"
            };

            var r2 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0002",
                IdCliente = clientes[1].IdCliente,
                IdQuarto = quartos[1].IdQuarto,
                DataEntrada = hoje,
                DataSaida = hoje.AddDays(2),
                NHospedes = 2,
                NAdultos = 2,
                NCriancas = 0,
                Estado = "confirmada",
                Origem = "recepcao",
                ValorTotal = 150000m,
                DataCriacao = DateTime.UtcNow.AddDays(-2),
                IdFuncionario = 2,
                AceitePolitica = true,
                AceiteDados = true
            };

            var r3 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0003",
                IdCliente = clientes[2].IdCliente,
                IdQuarto = quartos[2].IdQuarto,
                DataEntrada = hoje.AddDays(-1),
                DataSaida = hoje.AddDays(2),
                NHospedes = 2,
                NAdultos = 2,
                NCriancas = 0,
                Estado = "em_curso",
                Origem = "site",
                ValorTotal = 225000m,
                DataCriacao = DateTime.UtcNow.AddDays(-5),
                IdFuncionario = 2,
                AceitePolitica = true,
                AceiteDados = true
            };
            quartos[2].Estado = "ocupado";

            var r4 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0004",
                IdCliente = clientes[3].IdCliente,
                IdQuarto = quartos[3].IdQuarto,
                DataEntrada = hoje.AddDays(-4),
                DataSaida = hoje.AddDays(-1),
                NHospedes = 3,
                NAdultos = 2,
                NCriancas = 1,
                Estado = "concluida",
                Origem = "recepcao",
                ValorTotal = 420000m,
                DataCriacao = DateTime.UtcNow.AddDays(-8),
                IdFuncionario = 2,
                AceitePolitica = true,
                AceiteDados = true
            };

            var r5 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0005",
                IdCliente = clientes[4].IdCliente,
                IdQuarto = quartos[4].IdQuarto,
                DataEntrada = hoje.AddDays(5),
                DataSaida = hoje.AddDays(7),
                NHospedes = 2,
                NAdultos = 2,
                NCriancas = 0,
                Estado = "cancelada",
                Origem = "site",
                ValorTotal = 320000m,
                DataCriacao = DateTime.UtcNow.AddDays(-3),
                DataCancelamento = DateTime.UtcNow.AddDays(-1),
                MotivoCancelamento = "Alteração de voo",
                AceitePolitica = true,
                AceiteDados = true
            };

            var r6 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0006",
                IdCliente = clientes[5].IdCliente,
                IdQuarto = quartos[5].IdQuarto,
                DataEntrada = hoje.AddDays(-2),
                DataSaida = hoje.AddDays(-1),
                NHospedes = 2,
                NAdultos = 2,
                NCriancas = 0,
                Estado = "no_show",
                Origem = "telefone",
                ValorTotal = 220000m,
                DataCriacao = DateTime.UtcNow.AddDays(-4),
                IdFuncionario = 2,
                AceitePolitica = true,
                AceiteDados = true
            };

            var quartoDeluxe = quartos.First(q => q.TipoQuarto.Designacao == "Deluxe Suite" && q.Estado == "livre");
            var rDeluxe6 = new Reserva
            {
                Codigo = $"PSH-{hoje.Year}-0007",
                IdCliente = clientes[6].IdCliente,
                IdQuarto = quartoDeluxe.IdQuarto,
                DataEntrada = hoje.AddDays(10),
                DataSaida = hoje.AddDays(12),
                NHospedes = 6,
                NAdultos = 4,
                NCriancas = 2,
                Estado = "confirmada",
                Origem = "site",
                ValorTotal = 540000m, // 2 noites x (240 000 + 2 extras x 15 000)
                DataCriacao = DateTime.UtcNow.AddHours(-1),
                IdFuncionario = 2,
                AceitePolitica = true,
                AceiteDados = true,
                PedidosEspeciais = "Preparar 2 sofás-cama para as crianças"
            };

            db.Reservas.AddRange(r1, r2, r3, r4, r5, r6, rDeluxe6);
            await db.SaveChangesAsync(ct);

            var h3 = new Hospedagem
            {
                IdReserva = r3.IdReserva,
                IdCliente = r3.IdCliente,
                IdQuarto = r3.IdQuarto,
                DataCheckin = DateTime.UtcNow.AddDays(-1),
                Estado = "activa",
                IdFuncionario = 2
            };
            var h4 = new Hospedagem
            {
                IdReserva = r4.IdReserva,
                IdCliente = r4.IdCliente,
                IdQuarto = r4.IdQuarto,
                DataCheckin = DateTime.UtcNow.AddDays(-4),
                DataCheckout = DateTime.UtcNow.AddDays(-1),
                Estado = "encerrada",
                IdFuncionario = 2
            };
            db.Hospedagens.AddRange(h3, h4);
            await db.SaveChangesAsync(ct);

            db.Pagamentos.AddRange(
                new Pagamento
                {
                    NumeroComprovativo = $"CMP-{hoje.Year}-00001",
                    IdReserva = r2.IdReserva,
                    Valor = 50000m,
                    Metodo = "tpa",
                    Tipo = "sinal",
                    Estado = "validado",
                    DataPagamento = DateTime.UtcNow.AddDays(-1),
                    IdFuncionario = 2
                },
                new Pagamento
                {
                    NumeroComprovativo = $"CMP-{hoje.Year}-00002",
                    IdReserva = r4.IdReserva,
                    IdHospedagem = h4.IdHospedagem,
                    Valor = 420000m,
                    Metodo = "transferencia",
                    Tipo = "final",
                    Estado = "validado",
                    DataPagamento = DateTime.UtcNow.AddDays(-1),
                    IdFuncionario = 2
                }
            );
            await db.SaveChangesAsync(ct);
        }

        // 6. Produtos Jool Chocolate (Secção 15.3)
        if (!await db.JoolProdutos.AnyAsync(ct))
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            db.JoolProdutos.AddRange(
                new JoolProduto { Categoria = "caixa", NomePt = "Caixa Essencial 9 Pralinas", NomeEn = "Essential 9 Pralines Box", DescricaoPt = "Selecção de 9 pralinas artesanais com avelã tostada, flor de sal e cacau de São Tomé.", DescricaoEn = "Selection of 9 artisanal pralines with roasted hazelnut, sea salt and São Tomé cocoa.", NPecas = 9, Preco = 14000m, Imagem = "/img/jool/ChocolateBoxes.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Caixa Atelier 16 Peças", NomeEn = "Atelier 16 Pieces Box", DescricaoPt = "Ganaches de maracujá, café angolano, caramelo salgado e trufas negras.", DescricaoEn = "Passionfruit, Angolan coffee, salted caramel ganaches and dark truffles.", NPecas = 16, Preco = 24000m, Imagem = "/img/jool/ChocolateBoxes.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Grande Sortido 24 Peças", NomeEn = "Grand Assortment 24 Pieces", DescricaoPt = "O sortido completo do atelier em 24 criações de chocolate negro, leite e branco.", DescricaoEn = "The complete atelier assortment in 24 dark, milk and white chocolate creations.", NPecas = 24, Preco = 36000m, Imagem = "/img/jool/ChocolateBoxes.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Trufas de Cacau Puro (9 peças)", NomeEn = "Pure Cocoa Truffles (9 pieces)", DescricaoPt = "Trufas sedosas 72% cacau envoltas em pó de cacau torrado.", DescricaoEn = "Silky 72% cocoa truffles dusted with roasted cocoa powder.", NPecas = 9, Preco = 16000m, Imagem = "/img/jool/JoolPicture.webp", Activo = true },
                new JoolProduto { Categoria = "caixa", NomePt = "Ganaches de Frutos Tropicais (16 peças)", NomeEn = "Tropical Fruit Ganaches (16 pieces)", DescricaoPt = "Manga, múcua, maracujá e limão em cobertura de chocolate fino.", DescricaoEn = "Mango, baobab, passionfruit and lime coated in fine chocolate.", NPecas = 16, Preco = 26000m, Imagem = "/img/jool/JoolPicture.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Colecção Celebração Dourada", NomeEn = "Golden Celebration Collection", DescricaoPt = "Caixa de assinatura com fita dourada e 24 bombons seleccionados.", DescricaoEn = "Signature gift box with gold ribbon and 24 selected bonbons.", NPecas = 24, Preco = 45000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Colecção Executivo Luanda", NomeEn = "Luanda Executive Collection", DescricaoPt = "Presente institucional com 16 peças e tablete de origem única.", DescricaoEn = "Corporate gift featuring 16 pieces and a single-origin bar.", NPecas = 17, Preco = 38000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Colecção Agradecimento (12 peças)", NomeEn = "Thank You Collection (12 pieces)", DescricaoPt = "Sortido delicado pensado para ofertas e ocasiões especiais.", DescricaoEn = "Delicate assortment crafted for thoughtful gifting.", NPecas = 12, Preco = 21000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "colecao_oferta", NomePt = "Cofre Supremo Palmeiras (32 peças)", NomeEn = "Palmeiras Supreme Coffer (32 pieces)", DescricaoPt = "Apresentação de gala em dois níveis com as melhores criações Jool.", DescricaoEn = "Two-tier presentation box with Jool's finest creations.", NPecas = 32, Preco = 65000m, Imagem = "/img/jool/GiftCollections.webp", Activo = true },
                new JoolProduto { Categoria = "sazonal", NomePt = "Edição Atlântico & Flor de Sal", NomeEn = "Atlantic & Sea Salt Edition", DescricaoPt = "Caramelo líquido com flor de sal do Namibe em chocolate 70%.", DescricaoEn = "Liquid caramel with Namibe sea salt in 70% dark chocolate.", NPecas = 12, Preco = 28000m, Imagem = "/img/jool/SeasonalSpecials.webp", Activo = true, DisponivelAte = hoje.AddDays(60) },
                new JoolProduto { Categoria = "sazonal", NomePt = "Edição Café do Kwanza Sul", NomeEn = "Kwanza Sul Coffee Edition", DescricaoPt = "Infusão de arábica angolano e cardamomo em ganache cremosa.", DescricaoEn = "Angolan arabica and cardamom infusion in creamy ganache.", NPecas = 12, Preco = 29000m, Imagem = "/img/jool/SeasonalSpecials.webp", Activo = true, DisponivelAte = hoje.AddDays(45) },
                new JoolProduto { Categoria = "sazonal", NomePt = "Edição Cacau Selvagem 80%", NomeEn = "Wild Cocoa 80% Edition", DescricaoPt = "Colheita limitada de cacau intenso com notas de frutos vermelhos.", DescricaoEn = "Limited harvest of intense cocoa with red berry notes.", NPecas = 9, Preco = 19500m, Imagem = "/img/jool/SeasonalSpecials.webp", Activo = true, DisponivelAte = hoje.AddDays(30) }
            );
            await db.SaveChangesAsync(ct);
        }
    }
}

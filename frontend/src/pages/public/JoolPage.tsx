import { useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { HotelInfo } from "../../shared/types";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { getFirstHorizontalImage, getFirstVideo, getMediaAlt } from "../../shared/media-utils";
import { AccessibleHeroVideo } from "../../shared/ui/AccessibleHeroVideo";
import { PublicLayout } from "./PublicLayout";

interface JoolProduto {
  id_produto: number;
  categoria: "caixa" | "colecao_oferta" | "sazonal";
  nome_pt: string;
  nome_en: string;
  descricao_pt: string;
  descricao_en: string;
  n_pecas: number;
  preco: number;
  imagem: string;
  disponivel_ate: string | null;
}

export function JoolPage() {
  const { i18n } = useTranslation();
  const isEn = i18n.language === "en";

  const { data: hotelInfo } = useQuery({
    queryKey: ["public-hotel-info"],
    queryFn: () => apiFetch<HotelInfo>("/api/public/hotel-info", { auth: false }),
  });

  const { data: produtos = [] } = useQuery({
    queryKey: ["public-jool-produtos"],
    queryFn: () => apiFetch<JoolProduto[]>("/api/public/jool/produtos", { auth: false }),
  });

  const video = getFirstVideo("jool");
  const poster = getFirstHorizontalImage("jool", "JoolPicture")?.path ?? "/img/jool/JoolPicture.webp";
  const imgBoxes = getFirstHorizontalImage("jool", "ChocolateBoxes")?.path ?? poster;
  const imgGifts = getFirstHorizontalImage("jool", "GiftCollections")?.path ?? poster;
  const imgSeasonal = getFirstHorizontalImage("jool", "SeasonalSpecials")?.path ?? poster;
  const imgBoutique = getFirstHorizontalImage("jool", "AtTheBoutique")?.path ?? poster;

  // Encomenda state
  const [abrirEncomenda, setAbrirEncomenda] = useState(false);
  const [quantidades, setQuantidades] = useState<Record<number, number>>({});
  const [encNome, setEncNome] = useState("");
  const [encTel, setEncTel] = useState("+244 ");
  const [encEmail, setEncEmail] = useState("");
  const [tipoEntrega, setTipoEntrega] = useState<"levantamento" | "entrega">("levantamento");
  const [morada, setMorada] = useState("");
  const minData48h = new Date(Date.now() + 50 * 3600 * 1000).toISOString().slice(0, 10);
  const [dataPretendida, setDataPretendida] = useState(minData48h);
  const [mensagemCartao, setMensagemCartao] = useState("");
  const [encConsent, setEncConsent] = useState(false);
  const [encHoneypot, setEncHoneypot] = useState("");
  const [encIdemp] = useState(() => crypto.randomUUID());
  const [encRes, setEncRes] = useState<{ codigo: string; total: number; mensagem: string } | null>(null);
  const [encErro, setEncErro] = useState<string | null>(null);

  // Marcação boutique state
  const [abrirBoutique, setAbrirBoutique] = useState(false);
  const [btqNome, setBtqNome] = useState("");
  const [btqTel, setBtqTel] = useState("+244 ");
  const [btqEmail, setBtqEmail] = useState("");
  const [btqDataHora, setBtqDataHora] = useState("");
  const [btqPessoas, setBtqPessoas] = useState(2);
  const [btqTipo, setBtqTipo] = useState<"visita" | "degustacao">("degustacao");
  const [btqConsent, setBtqConsent] = useState(false);
  const [btqHoneypot, setBtqHoneypot] = useState("");
  const [btqIdemp] = useState(() => crypto.randomUUID());
  const [btqRes, setBtqRes] = useState<{ codigo: string; mensagem: string } | null>(null);
  const [btqErro, setBtqErro] = useState<string | null>(null);

  const totalEncomenda = produtos.reduce((acc, p) => acc + p.preco * (quantidades[p.id_produto] ?? 0), 0);

  const handleEncomendar = async (e: FormEvent) => {
    e.preventDefault();
    setEncErro(null);
    const itens = Object.entries(quantidades)
      .filter(([, q]) => q > 0)
      .map(([id, q]) => ({ id_produto: Number(id), quantidade: q }));

    if (itens.length === 0) {
      setEncErro(isEn ? "Select at least one product." : "Seleccione pelo menos um produto.");
      return;
    }

    try {
      const data = await apiFetch<{ codigo: string; total: number; mensagem: string }>(
        "/api/public/jool/encomendas",
        {
          method: "POST",
          auth: false,
          headers: { "Idempotency-Key": encIdemp },
          body: {
            nome: encNome,
            telefone: encTel,
            email: encEmail,
            tipo_entrega: tipoEntrega,
            morada: tipoEntrega === "entrega" ? morada : null,
            data_pretendida: dataPretendida,
            mensagem_cartao: mensagemCartao || null,
            consentimento: encConsent,
            itens,
            idioma: isEn ? "en" : "pt",
            website: encHoneypot || null,
          },
        }
      );
      setEncRes(data);
    } catch (err) {
      setEncErro(err instanceof Error ? err.message : "Erro ao registar encomenda.");
    }
  };

  const handleMarcarBoutique = async (e: FormEvent) => {
    e.preventDefault();
    setBtqErro(null);
    try {
      const data = await apiFetch<{ codigo: string; mensagem: string }>("/api/public/boutique/marcacoes", {
        method: "POST",
        auth: false,
        headers: { "Idempotency-Key": btqIdemp },
        body: {
          nome: btqNome,
          telefone: btqTel,
          email: btqEmail,
          data_hora: new Date(btqDataHora).toISOString(),
          n_pessoas: btqPessoas,
          tipo: btqTipo,
          consentimento: btqConsent,
          idioma: isEn ? "en" : "pt",
          website: btqHoneypot || null,
        },
      });
      setBtqRes(data);
    } catch (err) {
      setBtqErro(err instanceof Error ? err.message : "Erro ao registar marcação.");
    }
  };

  const sazonais = produtos.filter((p) => p.categoria === "sazonal");

  return (
    <PublicLayout>
      {/* HERO COM VÍDEO */}
      <section className="relative h-[70vh] min-h-[460px] w-full overflow-hidden bg-[#4A2C1D]">
        <AccessibleHeroVideo
          src={video?.path}
          poster={poster}
          alt={getMediaAlt(poster, i18n.language, "Jool Chocolate Atelier")}
          labelPause={isEn ? "Pause video" : "Pausar vídeo"}
          labelPlay={isEn ? "Play video" : "Reproduzir vídeo"}
        />
        <div className="absolute inset-0 bg-[#4A2C1D]/55" />
        <div className="relative z-10 h-full max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col justify-center items-start text-ivory">
          <p className="text-xs uppercase tracking-[0.26em] text-gold-light mb-3">
            {isEn ? "Artisanal Chocolate Atelier · Palmeiras Suite Hotel" : "Atelier de Chocolate Artesanal · Palmeiras Suite Hotel"}
          </p>
          <h1 className="font-display text-4xl sm:text-6xl tracking-[0.06em]">JOOL CHOCOLATE</h1>
          <p className="mt-4 text-base sm:text-lg text-ivory/90 max-w-xl font-light">
            {isEn
              ? "Small-batch pralines, truffles and single-origin cocoa creations crafted daily inside our hotel atelier."
              : "Pralinas, trufas e criações de cacau de origem única moldadas diariamente à mão no nosso atelier."}
          </p>
          <a
            href="#menu-jool"
            className="mt-7 px-6 py-2.5 text-xs uppercase tracking-[0.2em] border border-gold-light text-ivory hover:bg-[#4A2C1D] rounded-sm transition-colors"
          >
            {isEn ? "View menu" : "Ver menu"}
          </a>
        </div>
      </section>

      {/* 4 SECÇÕES EDITORIAIS COM RITMOS DIFERENTES */}
      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-20">
          {/* 1) Caixas de Chocolate */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-10 items-center">
            <div className="lg:col-span-6">
              <img src={imgBoxes} alt={getMediaAlt(imgBoxes, i18n.language, "Caixas de Chocolate")} loading="lazy" width={800} height={540} className="w-full h-80 object-cover rounded-sm border border-[#4A2C1D]/25" />
            </div>
            <div className="lg:col-span-6 space-y-4">
              <p className="text-xs uppercase tracking-[0.22em] text-[#4A2C1D] font-semibold">01 · {isEn ? "Artisanal Boxes" : "Atelier"}</p>
              <h2 className="font-display text-3xl sm:text-4xl text-charcoal">{isEn ? "Chocolate Boxes" : "Caixas de Chocolate"}</h2>
              <p className="text-charcoal-muted leading-relaxed">
                {isEn
                  ? "Curated assortments of 9, 16 or 24 pralines, truffles and fruit ganaches tempered in small batches."
                  : "Sortidos de 9, 16 ou 24 pralinas, trufas e ganaches artesanais preparados em pequenas fornadas diárias."}
              </p>
              <button
                type="button"
                onClick={() => setAbrirEncomenda(true)}
                className="px-5 py-2.5 text-xs uppercase tracking-[0.18em] bg-[#4A2C1D] text-ivory hover:bg-forest rounded-sm transition-colors"
              >
                {isEn ? "Place order" : "Fazer encomenda"}
              </button>
            </div>
          </div>

          {/* 2) Colecções de Oferta (Faixa de cor cheia) */}
          <div className="bg-[#4A2C1D] text-ivory p-8 sm:p-12 rounded-sm grid grid-cols-1 lg:grid-cols-12 gap-8 items-center border border-gold/30">
            <div className="lg:col-span-7 space-y-4">
              <p className="text-xs uppercase tracking-[0.22em] text-gold-light">02 · {isEn ? "Signature Gifting" : "Assinatura"}</p>
              <h2 className="font-display text-3xl sm:text-4xl">{isEn ? "Gift Collections" : "Colecções de Oferta"}</h2>
              <p className="text-ivory/85 leading-relaxed">
                {isEn
                  ? "Presentation boxes finished with gold ribbon for celebrations, corporate hospitality and memorable gestures."
                  : "Caixas de assinatura preparadas para celebrações, agradecimentos e ofertas institucionais."}
              </p>
              <a
                href={`tel:${(hotelInfo?.telefone ?? "+244222000100").replace(/\s+/g, "")}`}
                className="inline-block px-5 py-2.5 text-xs uppercase tracking-[0.18em] border border-gold-light text-ivory hover:bg-gold hover:text-charcoal rounded-sm transition-colors"
              >
                {isEn ? "Call atelier" : "Ligar"} · {hotelInfo?.telefone ?? "+244 222 000 100"}
              </a>
            </div>
            <div className="lg:col-span-5">
              <img src={imgGifts} alt={getMediaAlt(imgGifts, i18n.language, "Colecções de Oferta")} loading="lazy" width={700} height={480} className="w-full h-64 object-cover rounded-sm" />
            </div>
          </div>

          {/* 3) Edições Sazonais */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-10 items-center">
            <div className="lg:col-span-6 lg:order-2">
              <img src={imgSeasonal} alt={getMediaAlt(imgSeasonal, i18n.language, "Edições Sazonais")} loading="lazy" width={800} height={540} className="w-full h-80 object-cover rounded-sm border border-gold/25" />
            </div>
            <div className="lg:col-span-6 space-y-4">
              <p className="text-xs uppercase tracking-[0.22em] text-gold-dark font-semibold">03 · {isEn ? "Limited Harvest" : "Edição Limitada"}</p>
              <h2 className="font-display text-3xl sm:text-4xl text-charcoal">{isEn ? "Seasonal Specials" : "Edições Sazonais"}</h2>
              <p className="text-charcoal-muted leading-relaxed">
                {isEn
                  ? "Limited creations infused with Kwanza Sul coffee, Namibe sea salt and single-harvest African cocoa."
                  : "Edições limitadas com café do Kwanza Sul, flor de sal do Namibe e colaborações sazonais."}
              </p>
              {sazonais.length > 0 && sazonais[0].disponivel_ate && (
                <p className="text-xs text-[#4A2C1D] font-medium">
                  {isEn ? "Available until" : "Disponível até"}: {formatarData(sazonais[0].disponivel_ate)}
                </p>
              )}
              <a
                href="#sazonais-lista"
                className="inline-block px-5 py-2.5 text-xs uppercase tracking-[0.18em] border border-[#4A2C1D] text-[#4A2C1D] hover:bg-[#4A2C1D] hover:text-ivory rounded-sm transition-colors"
              >
                {isEn ? "Discover seasonal editions" : "Conhecer as edições"}
              </a>
            </div>
          </div>

          {/* 4) Na Boutique */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-10 items-center border-t border-charcoal/15 pt-14">
            <div className="lg:col-span-5">
              <img src={imgBoutique} alt={getMediaAlt(imgBoutique, i18n.language, "Na Boutique")} loading="lazy" width={700} height={500} className="w-full h-72 object-cover rounded-sm" />
            </div>
            <div className="lg:col-span-7 space-y-4">
              <p className="text-xs uppercase tracking-[0.22em] text-forest font-semibold">04 · {isEn ? "In-Hotel Experience" : "Experiência Presencial"}</p>
              <h2 className="font-display text-3xl sm:text-4xl text-charcoal">{isEn ? "At the Boutique" : "Na Boutique"}</h2>
              <p className="text-charcoal-muted leading-relaxed">
                {isEn
                  ? "Visit our boutique inside Palmeiras Suite Hotel for guided tastings and bespoke box curation (1 to 10 guests)."
                  : "Visite a boutique no piso térreo do hotel para provas guiadas de cacau e selecção personalizada (1 a 10 pessoas)."}
              </p>
              <button
                type="button"
                onClick={() => setAbrirBoutique((v) => !v)}
                className="px-5 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm transition-colors"
              >
                {isEn ? "Book a visit" : "Marcar visita"}
              </button>
            </div>
          </div>
        </div>
      </section>

      {/* MENU DE PRODUTOS (DA API) */}
      <section id="menu-jool" className="py-16 bg-ivory-warm/70 border-y border-charcoal/10">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-10">
          <div className="flex flex-wrap items-end justify-between gap-4">
            <div>
              <p className="text-xs uppercase tracking-[0.22em] text-[#4A2C1D]">Jool Chocolate</p>
              <h2 className="font-display text-3xl sm:text-4xl text-charcoal">{isEn ? "Atelier Menu" : "Menu de Produtos"}</h2>
            </div>
            <button
              type="button"
              onClick={() => setAbrirEncomenda(true)}
              className="px-5 py-2.5 text-xs uppercase tracking-[0.18em] bg-[#4A2C1D] text-ivory rounded-sm"
            >
              {isEn ? "Order online" : "Encomendar"}
            </button>
          </div>

          {(["caixa", "colecao_oferta", "sazonal"] as const).map((cat) => {
            const lista = produtos.filter((p) => p.categoria === cat);
            if (lista.length === 0) return null;
            const tituloCat =
              cat === "caixa"
                ? isEn ? "Chocolate Boxes" : "Caixas de Chocolate"
                : cat === "colecao_oferta"
                  ? isEn ? "Gift Collections" : "Colecções de Oferta"
                  : isEn ? "Seasonal Editions" : "Edições Sazonais";

            return (
              <div key={cat} id={cat === "sazonal" ? "sazonais-lista" : undefined} className="space-y-4">
                <h3 className="font-display text-2xl text-[#4A2C1D] border-b border-[#4A2C1D]/20 pb-2">
                  {tituloCat}
                </h3>
                <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
                  {lista.map((p) => (
                    <div key={p.id_produto} className="bg-ivory-paper border border-charcoal/15 p-4 rounded-sm flex flex-col justify-between space-y-3">
                      <div className="space-y-2">
                        <div className="flex justify-between items-baseline gap-2">
                          <h4 className="font-display text-xl text-charcoal">{isEn ? p.nome_en : p.nome_pt}</h4>
                          <span className="text-xs text-charcoal-muted shrink-0">{p.n_pecas} {isEn ? "pcs" : "peças"}</span>
                        </div>
                        <p className="text-xs text-charcoal-muted leading-relaxed">{isEn ? p.descricao_en : p.descricao_pt}</p>
                        {p.disponivel_ate && (
                          <p className="text-[11px] text-[#4A2C1D]">
                            {isEn ? "Until" : "Até"} {formatarData(p.disponivel_ate)}
                          </p>
                        )}
                      </div>
                      <div className="flex items-center justify-between pt-2 border-t border-charcoal/10">
                        <strong className="text-forest">{formatarKz(p.preco)}</strong>
                        <button
                          type="button"
                          onClick={() => {
                            setQuantidades((prev) => ({ ...prev, [p.id_produto]: (prev[p.id_produto] ?? 0) + 1 }));
                            setAbrirEncomenda(true);
                          }}
                          className="text-xs uppercase tracking-[0.14em] text-[#4A2C1D] underline"
                        >
                          {isEn ? "Add to order" : "Adicionar"}
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            );
          })}
        </div>
      </section>

      {/* FORMULÁRIO ENCOMENDA */}
      {abrirEncomenda && (
        <section className="py-12 bg-ivory-paper border-b border-charcoal/15">
          <div className="max-w-3xl mx-auto px-4 space-y-5">
            <div className="flex justify-between items-center">
              <h2 className="font-display text-3xl text-charcoal">{isEn ? "Jool Order" : "Fazer Encomenda Jool"}</h2>
              <button type="button" onClick={() => setAbrirEncomenda(false)} className="text-xs underline">Fechar</button>
            </div>

            {encRes ? (
              <div className="p-5 bg-emerald-900/10 border border-emerald-900/25 rounded-sm space-y-2">
                <p className="font-semibold text-emerald-900">{encRes.mensagem}</p>
                <p className="text-sm">Código: <strong className="font-mono">{encRes.codigo}</strong> · Total: <strong>{formatarKz(encRes.total)}</strong></p>
              </div>
            ) : (
              <form onSubmit={handleEncomendar} className="space-y-4">
                {encErro && <div className="p-3 text-sm bg-red-900/10 text-red-900 border border-red-900/25 rounded-sm">{encErro}</div>}
                <input type="text" tabIndex={-1} autoComplete="off" value={encHoneypot} onChange={(e) => setEncHoneypot(e.target.value)} className="hidden" aria-hidden="true" />

                <div className="space-y-2 max-h-60 overflow-y-auto border border-charcoal/15 p-3 rounded-sm bg-ivory">
                  {produtos.map((p) => (
                    <div key={p.id_produto} className="flex items-center justify-between text-xs py-1">
                      <span>{isEn ? p.nome_en : p.nome_pt} ({formatarKz(p.preco)})</span>
                      <input
                        type="number"
                        min={0}
                        max={20}
                        value={quantidades[p.id_produto] ?? 0}
                        onChange={(e) => setQuantidades((prev) => ({ ...prev, [p.id_produto]: Number(e.target.value) }))}
                        className="w-16 px-2 py-1 border border-charcoal/20 rounded-sm bg-ivory-paper"
                      />
                    </div>
                  ))}
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
                  <input required placeholder={isEn ? "Full name" : "Nome completo"} value={encNome} onChange={(e) => setEncNome(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required placeholder={isEn ? "Phone" : "Telefone"} value={encTel} onChange={(e) => setEncTel(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="email" placeholder="E-mail" value={encEmail} onChange={(e) => setEncEmail(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="date" min={minData48h} value={dataPretendida} onChange={(e) => setDataPretendida(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <select value={tipoEntrega} onChange={(e) => setTipoEntrega(e.target.value as "levantamento" | "entrega")} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm">
                    <option value="levantamento">{isEn ? "Boutique pickup" : "Levantamento na boutique"}</option>
                    <option value="entrega">{isEn ? "Delivery" : "Entrega"}</option>
                  </select>
                  {tipoEntrega === "entrega" && (
                    <input required placeholder={isEn ? "Delivery address" : "Morada de entrega"} value={morada} onChange={(e) => setMorada(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  )}
                </div>

                <input placeholder={isEn ? "Card message (optional)" : "Mensagem para o cartão (opcional)"} value={mensagemCartao} onChange={(e) => setMensagemCartao(e.target.value)} className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm" />

                <label className="flex items-center gap-2 text-xs text-charcoal-muted">
                  <input type="checkbox" checked={encConsent} onChange={(e) => setEncConsent(e.target.checked)} required />
                  <span>{isEn ? "I consent to the processing of my data for this order." : "Autorizo o tratamento dos meus dados para esta encomenda."}</span>
                </label>

                <div className="flex items-center justify-between pt-2">
                  <strong className="text-lg text-forest">Total: {formatarKz(totalEncomenda)}</strong>
                  <button type="submit" className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-[#4A2C1D] text-ivory rounded-sm">
                    {isEn ? "Confirm order" : "Confirmar encomenda"}
                  </button>
                </div>
              </form>
            )}
          </div>
        </section>
      )}

      {/* FORMULÁRIO MARCAÇÃO BOUTIQUE */}
      {abrirBoutique && (
        <section className="py-12 bg-ivory-paper border-b border-charcoal/15">
          <div className="max-w-2xl mx-auto px-4 space-y-5">
            <h2 className="font-display text-3xl text-charcoal">{isEn ? "Book a Boutique Visit" : "Marcar Visita na Boutique"}</h2>
            {btqRes ? (
              <div className="p-5 bg-emerald-900/10 border border-emerald-900/25 rounded-sm space-y-1">
                <p className="font-semibold text-emerald-900">{btqRes.mensagem}</p>
                <p className="text-sm">Código: <strong className="font-mono">{btqRes.codigo}</strong></p>
              </div>
            ) : (
              <form onSubmit={handleMarcarBoutique} className="space-y-4 text-sm">
                {btqErro && <div className="p-3 bg-red-900/10 text-red-900 border border-red-900/25 rounded-sm">{btqErro}</div>}
                <input type="text" tabIndex={-1} autoComplete="off" value={btqHoneypot} onChange={(e) => setBtqHoneypot(e.target.value)} className="hidden" aria-hidden="true" />
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <input required placeholder={isEn ? "Full name" : "Nome"} value={btqNome} onChange={(e) => setBtqNome(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required placeholder={isEn ? "Phone" : "Telefone"} value={btqTel} onChange={(e) => setBtqTel(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="email" placeholder="E-mail" value={btqEmail} onChange={(e) => setBtqEmail(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="datetime-local" value={btqDataHora} onChange={(e) => setBtqDataHora(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="number" min={1} max={10} value={btqPessoas} onChange={(e) => setBtqPessoas(Number(e.target.value))} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <select value={btqTipo} onChange={(e) => setBtqTipo(e.target.value as "visita" | "degustacao")} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm">
                    <option value="visita">{isEn ? "Boutique visit" : "Visita"}</option>
                    <option value="degustacao">{isEn ? "Tasting session" : "Degustação"}</option>
                  </select>
                </div>
                <label className="flex items-center gap-2 text-xs text-charcoal-muted">
                  <input type="checkbox" checked={btqConsent} onChange={(e) => setBtqConsent(e.target.checked)} required />
                  <span>{isEn ? "I consent to the processing of my data." : "Autorizo o tratamento dos meus dados."}</span>
                </label>
                <button type="submit" className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory rounded-sm">
                  {isEn ? "Confirm booking" : "Confirmar marcação"}
                </button>
              </form>
            )}
          </div>
        </section>
      )}
    </PublicLayout>
  );
}

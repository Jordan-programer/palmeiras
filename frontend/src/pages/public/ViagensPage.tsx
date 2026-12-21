import { useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { HotelInfo } from "../../shared/types";
import { getFirstHorizontalImage, getMediaAlt } from "../../shared/media-utils";
import { PublicLayout } from "./PublicLayout";

const SERVICOS_VIAGEM = [
  { id: "planeamento", pt: "Planeamento de viagem à medida", en: "Tailor-made travel planning", descPt: "Itinerários construídos ao ritmo do viajante.", descEn: "Itineraries built around your pace." },
  { id: "bilhetica", pt: "Bilhética aérea", en: "Flight ticketing", descPt: "Emissão e gestão de voos nacionais e internacionais.", descEn: "Domestic and international flight reservations." },
  { id: "vistos", pt: "Apoio a vistos turísticos", en: "Tourist visa assistance", descPt: "Orientação documental e agendamento consular.", descEn: "Document guidance and consular scheduling." },
  { id: "alojamento", pt: "Alojamento e aluguer de viaturas", en: "Accommodation & car rentals", descPt: "Selecção de hotéis parceiros e frota com motorista.", descEn: "Curated partner hotels and chauffeur vehicles." },
  { id: "eventos", pt: "Apoio à organização de eventos", en: "Event travel support", descPt: "Logística de delegações e grupos empresariais.", descEn: "Logistics for delegations and corporate groups." },
  { id: "transfers", pt: "Transfers e seguro de viagem", en: "Transfers & travel insurance", descPt: "Recepção no aeroporto e cobertura internacional.", descEn: "Airport reception and international coverage." },
];

export function ViagensPage() {
  const { i18n } = useTranslation();
  const isEn = i18n.language === "en";

  const { data: hotelInfo } = useQuery({
    queryKey: ["public-hotel-info"],
    queryFn: () => apiFetch<HotelInfo>("/api/public/hotel-info", { auth: false }),
  });

  const heroImg = getFirstHorizontalImage("travel", "hero")?.path ?? "/img/travel/hero.webp";
  const imgAngola = getFirstHorizontalImage("travel", "AngolanWonder")?.path ?? "/img/travel/AngolanWonder.jpg";
  const imgGlobal = getFirstHorizontalImage("travel", "GlobalGateway")?.path ?? "/img/travel/GlobalGateway.jpg";
  const imgCustom = getFirstHorizontalImage("travel", "CustomizedItineraries")?.path ?? "/img/travel/CustomizedItineraries.jpg";

  const [mostrarForm, setMostrarForm] = useState(true);
  const [nome, setNome] = useState("");
  const [telefone, setTelefone] = useState("+244 ");
  const [email, setEmail] = useState("");
  const [servicos, setServicos] = useState<string[]>(["planeamento"]);
  const [destino, setDestino] = useState("");
  const [dataPartida, setDataPartida] = useState("");
  const [dataRegresso, setDataRegresso] = useState("");
  const [nViajantes, setNViajantes] = useState(2);
  const [orcamento, setOrcamento] = useState("");
  const [mensagem, setMensagem] = useState("");
  const [consentimento, setConsentimento] = useState(false);
  const [honeypot, setHoneypot] = useState("");
  const [idemp] = useState(() => crypto.randomUUID());
  const [resultado, setResultado] = useState<{ codigo: string; mensagem: string } | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const toggleServico = (id: string) => {
    setServicos((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    try {
      const res = await apiFetch<{ codigo: string; mensagem: string }>("/api/public/viagens/pedidos", {
        method: "POST",
        auth: false,
        headers: { "Idempotency-Key": idemp },
        body: {
          nome,
          telefone,
          email,
          servicos,
          destino,
          data_partida: dataPartida || null,
          data_regresso: dataRegresso || null,
          n_viajantes: nViajantes,
          orcamento_aproximado: orcamento || null,
          mensagem: mensagem || null,
          consentimento,
          idioma: isEn ? "en" : "pt",
          website: honeypot || null,
        },
      });
      setResultado(res);
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao enviar pedido.");
    }
  };

  return (
    <PublicLayout>
      {/* ABERTURA */}
      <section className="relative h-[62vh] min-h-[420px] overflow-hidden bg-forest">
        <img
          src={heroImg}
          alt={getMediaAlt(heroImg, i18n.language, "Viagens Palmeiras")}
          className="absolute inset-0 w-full h-full object-cover"
        />
        <div className="absolute inset-0 bg-charcoal/50" />
        <div className="relative z-10 h-full max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col justify-center items-start text-ivory">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light mb-3">
            {isEn ? "Palmeiras Travel Concierge" : "Concierge de Viagens · Palmeiras"}
          </p>
          <h1 className="font-display text-4xl sm:text-5xl max-w-2xl">
            {isEn ? "Bespoke journeys; the path matters as much as the destination." : "Viagens personalizadas; o percurso conta tanto como o destino."}
          </h1>
          <div className="mt-7 flex flex-wrap gap-3">
            <a
              href={`tel:${(hotelInfo?.telefone ?? "+244222000100").replace(/\s+/g, "")}`}
              className="px-5 py-2.5 text-xs uppercase tracking-[0.18em] border border-ivory/75 text-ivory hover:bg-ivory hover:text-forest rounded-sm"
            >
              {isEn ? "Call" : "Ligar"}
            </a>
            <a
              href="#pedir-roteiro"
              onClick={() => setMostrarForm(true)}
              className="px-5 py-2.5 text-xs uppercase tracking-[0.18em] bg-gold text-charcoal hover:bg-gold-light rounded-sm"
            >
              {isEn ? "Request itinerary" : "Pedir roteiro"}
            </a>
          </div>
        </div>
      </section>

      {/* 6 PILARES DE SERVIÇO (LISTA EDITORIAL) */}
      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <p className="text-xs uppercase tracking-[0.22em] text-gold-dark mb-2">{isEn ? "Services" : "Os Nossos Pilares"}</p>
          <h2 className="font-display text-3xl sm:text-4xl text-charcoal mb-8">
            {isEn ? "Six pillars of tailored travel" : "Seis serviços desenhados à sua medida"}
          </h2>
          <div className="divide-y divide-charcoal/15 border-t border-b border-charcoal/15">
            {SERVICOS_VIAGEM.map((s, idx) => (
              <div key={s.id} className="py-4 grid grid-cols-1 md:grid-cols-12 gap-2 items-baseline">
                <span className="md:col-span-1 text-xs font-mono text-gold-dark">0{idx + 1}</span>
                <h3 className="md:col-span-5 font-display text-xl text-charcoal">{isEn ? s.en : s.pt}</h3>
                <p className="md:col-span-6 text-sm text-charcoal-muted">{isEn ? s.descEn : s.descPt}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* 3 COLUNAS SOBRE FUNDO VERDE-ESCURO */}
      <section className="py-16 bg-forest text-ivory">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-1 md:grid-cols-3 gap-8">
          {[
            {
              title: isEn ? "Wonders of Angola" : "Maravilhas de Angola",
              body: isEn
                ? "Discover Luanda's coastal charm and the monumental Kalandula Falls with private guides."
                : "Roteiros exclusivos por Luanda e pelas imponentes Quedas de Kalandula com guias locais.",
              img: imgAngola,
            },
            {
              title: isEn ? "Global Getaways" : "Escapadas pelo mundo",
              body: isEn
                ? "Curated stays in Venice, Serengeti safaris and overwater retreats in the Maldives."
                : "Experiências seleccionadas em Veneza, safaris no Serengeti e retiros nas Maldivas.",
              img: imgGlobal,
            },
            {
              title: isEn ? "Tailor-Made Itineraries" : "Roteiros à medida",
              body: isEn
                ? "Journeys built around your interests, connecting you with local artisans and culture."
                : "Viagens construídas em volta de cada cliente, com foco no artesanato e na cultura local.",
              img: imgCustom,
            },
          ].map((col) => (
            <article key={col.title} className="space-y-4 flex flex-col justify-between">
              <div className="space-y-2">
                <h3 className="font-display text-2xl text-gold-light">{col.title}</h3>
                <p className="text-sm text-ivory/85 leading-relaxed">{col.body}</p>
              </div>
              <img
                src={col.img}
                alt={getMediaAlt(col.img, i18n.language, col.title)}
                loading="lazy"
                width={640}
                height={400}
                className="w-full h-52 object-cover rounded-sm border border-gold/25"
              />
            </article>
          ))}
        </div>
      </section>

      {/* COMO COMEÇAR EM 3 PASSOS */}
      <section className="py-16 bg-ivory-paper border-b border-charcoal/10">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 space-y-8">
          <div className="flex flex-wrap items-end justify-between gap-4">
            <div>
              <p className="text-xs uppercase tracking-[0.22em] text-gold-dark">{isEn ? "Process" : "Como Começar"}</p>
              <h2 className="font-display text-3xl text-charcoal">{isEn ? "Three simple steps" : "Do primeiro contacto ao embarque"}</h2>
            </div>
            <button
              type="button"
              onClick={() => setMostrarForm(true)}
              className="px-5 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory rounded-sm"
            >
              {isEn ? "See more" : "Ver mais"}
            </button>
          </div>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
            {[
              { n: "01", t: isEn ? "Contact us" : "Contacte-nos", d: isEn ? "Share your dates and travel wishes." : "Indique datas, destinos e preferências." },
              { n: "02", t: isEn ? "Personal consultation" : "Consulta personalizada", d: isEn ? "Our specialist refines every detail." : "A nossa equipa desenha opções à medida." },
              { n: "03", t: isEn ? "Your custom itinerary" : "O seu roteiro à medida", d: isEn ? "Receive confirmed bookings and support." : "Receba o programa fechado com assistência contínua." },
            ].map((step) => (
              <div key={step.n} className="border-t border-gold/40 pt-4 space-y-1">
                <span className="text-xs font-mono text-gold-dark">{step.n}</span>
                <h3 className="font-display text-xl text-charcoal">{step.t}</h3>
                <p className="text-sm text-charcoal-muted">{step.d}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* FORMULÁRIO PEDIR ROTEIRO */}
      {mostrarForm && (
        <section id="pedir-roteiro" className="py-16">
          <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 space-y-6">
            <h2 className="font-display text-3xl text-charcoal">{isEn ? "Request Itinerary" : "Pedir Roteiro"}</h2>
            {resultado ? (
              <div className="p-6 bg-emerald-900/10 border border-emerald-900/25 rounded-sm space-y-2">
                <p className="font-semibold text-emerald-900">{resultado.mensagem}</p>
                <p className="text-sm">Código: <strong className="font-mono">{resultado.codigo}</strong></p>
              </div>
            ) : (
              <form onSubmit={handleSubmit} className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-4 text-sm">
                {erro && <div className="p-3 bg-red-900/10 text-red-900 border border-red-900/25 rounded-sm">{erro}</div>}
                <input type="text" tabIndex={-1} autoComplete="off" value={honeypot} onChange={(e) => setHoneypot(e.target.value)} className="hidden" aria-hidden="true" />
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <input required placeholder={isEn ? "Full name" : "Nome"} value={nome} onChange={(e) => setNome(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required placeholder={isEn ? "Phone" : "Telefone"} value={telefone} onChange={(e) => setTelefone(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="email" placeholder="E-mail" value={email} onChange={(e) => setEmail(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required placeholder={isEn ? "Destination" : "Destino pretendido"} value={destino} onChange={(e) => setDestino(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input type="date" value={dataPartida} onChange={(e) => setDataPartida(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input type="date" value={dataRegresso} onChange={(e) => setDataRegresso(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input type="number" min={1} value={nViajantes} onChange={(e) => setNViajantes(Number(e.target.value))} placeholder={isEn ? "Travelers" : "Nº viajantes"} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input placeholder={isEn ? "Approx. budget (optional)" : "Orçamento aproximado (opcional)"} value={orcamento} onChange={(e) => setOrcamento(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>

                <div className="space-y-1.5">
                  <span className="text-xs uppercase tracking-wider text-charcoal-muted block">{isEn ? "Requested services" : "Serviços pretendidos"}</span>
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-xs">
                    {SERVICOS_VIAGEM.map((s) => (
                      <label key={s.id} className="flex items-center gap-2 cursor-pointer">
                        <input type="checkbox" checked={servicos.includes(s.id)} onChange={() => toggleServico(s.id)} />
                        <span>{isEn ? s.en : s.pt}</span>
                      </label>
                    ))}
                  </div>
                </div>

                <textarea rows={3} placeholder={isEn ? "Message / preferences" : "Mensagem / detalhes da viagem"} value={mensagem} onChange={(e) => setMensagem(e.target.value)} className="w-full px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />

                <label className="flex items-center gap-2 text-xs text-charcoal-muted">
                  <input type="checkbox" checked={consentimento} onChange={(e) => setConsentimento(e.target.checked)} required />
                  <span>{isEn ? "I consent to the processing of my data." : "Autorizo o tratamento dos meus dados para este pedido."}</span>
                </label>

                <button type="submit" className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory rounded-sm">
                  {isEn ? "Submit request" : "Enviar pedido de roteiro"}
                </button>
              </form>
            )}
          </div>
        </section>
      )}
    </PublicLayout>
  );
}

import { useMemo, useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import { MEDIA_MANIFEST } from "../../shared/media-manifest";
import { getFirstHorizontalImage, getMediaAlt } from "../../shared/media-utils";
import { ImageLightbox, type LightboxImageItem } from "../../shared/ui/ImageLightbox";
import { PublicLayout } from "./PublicLayout";

interface EventoSala {
  id_sala: number;
  nome: string;
  area_m2: number;
  descricao_pt: string;
  descricao_en: string;
  imagem: string;
  capacidades: Record<string, number>;
}

const SERVICOS_EVENTO = [
  {
    id: "planeamento",
    imgMatch: "eventplanning&coordination",
    pt: "Planeamento e coordenação de eventos",
    en: "Event planning & coordination",
    desc_pt: "Acompanhamento dedicado do primeiro esboço ao encerramento, assegurando cronogramas e logística sem falhas.",
    desc_en: "Dedicated oversight from initial concept to closing applause, ensuring seamless timelines and logistics.",
  },
  {
    id: "audiovisuais",
    imgMatch: "av&technicalservices",
    pt: "Serviços audiovisuais e técnicos",
    en: "Audiovisual & technical services",
    desc_pt: "Sistemas de som, projecção, iluminação cénica e apoio técnico contínuo para apresentações e recepções.",
    desc_en: "Sound systems, projection, stage lighting and continuous technical support for briefings and receptions.",
  },
  {
    id: "catering",
    imgMatch: "catering&culinarydesign",
    pt: "Catering e design gastronómico",
    en: "Catering & culinary design",
    desc_pt: "Menus desenhados pela nossa cozinha, de pausas de café executivas a jantares de gala em vários momentos.",
    desc_en: "Bespoke menus crafted by our kitchen, from executive coffee breaks to multi-course gala dinners.",
  },
  {
    id: "decoracao",
    imgMatch: "venuestyling&décor",
    pt: "Decoração e montagem",
    en: "Venue styling & décor",
    desc_pt: "Ambientação de sala, arranjos florais e montagem personalizada segundo a identidade de cada encontro.",
    desc_en: "Bespoke room styling, floral arrangements and spatial staging tailored to the character of your gathering.",
  },
  {
    id: "casamentos",
    imgMatch: "weddingplanning",
    pt: "Casamentos",
    en: "Weddings",
    desc_pt: "Celebrações íntimas ou recepções no terraço panorâmico, com atenção ao detalhe e hospitalidade discreta.",
    desc_en: "Intimate ceremonies or sunset terrace receptions curated with quiet elegance and attentive hospitality.",
  },
  {
    id: "corporativo",
    imgMatch: "corporatepackages",
    pt: "Pacotes empresariais",
    en: "Corporate packages",
    desc_pt: "Soluções completas para conferências, conselhos de administração e lançamentos de marca em Talatona.",
    desc_en: "Turnkey solutions for conferences, board meetings and brand launches in Talatona.",
  },
];

function findMeetingImageByStem(stemLower: string) {
  return MEDIA_MANIFEST.meeting.find(
    (m) => m.type === "image" && m.name.replace(/\.[^.]+$/, "").toLowerCase() === stemLower
  );
}

export function EventosPage() {
  const { i18n } = useTranslation();
  const isEn = i18n.language === "en";

  const { data: salas = [] } = useQuery({
    queryKey: ["public-eventos-salas"],
    queryFn: () => apiFetch<EventoSala[]>("/api/public/eventos/salas", { auth: false }),
  });

  const heroMeeting = getFirstHorizontalImage("meeting", "1764849181.2469")?.path ?? "/img/meeting/1764849181.2469.jpg";

  const minData7d = new Date(Date.now() + 7 * 24 * 3600 * 1000).toISOString().slice(0, 10);
  const [nome, setNome] = useState("");
  const [empresa, setEmpresa] = useState("");
  const [telefone, setTelefone] = useState("+244 ");
  const [email, setEmail] = useState("");
  const [tipoEvento, setTipoEvento] = useState("conferencia");
  const [idSala, setIdSala] = useState<string>("");
  const [formato, setFormato] = useState("teatro");
  const [dataEvento, setDataEvento] = useState(minData7d);
  const [horaInicio, setHoraInicio] = useState("09:00");
  const [horaFim, setHoraFim] = useState("17:00");
  const [nPessoas, setNPessoas] = useState(40);
  const [servicos, setServicos] = useState<string[]>(["planeamento", "catering"]);
  const [mensagem, setMensagem] = useState("");
  const [consentimento, setConsentimento] = useState(false);
  const [honeypot, setHoneypot] = useState("");
  const [idemp] = useState(() => crypto.randomUUID());
  const [resultado, setResultado] = useState<{ codigo: string; aviso?: string | null; mensagem: string } | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [lightboxItems, setLightboxItems] = useState<LightboxImageItem[]>([]);
  const [lightboxIndex, setLightboxIndex] = useState(0);
  const [lightboxOpen, setLightboxOpen] = useState(false);

  const roomCapacityMedia = useMemo(() => findMeetingImageByStem("roomcapacity"), []);
  const roomMapMedia = useMemo(() => findMeetingImageByStem("roommap"), []);

  const openRoomLightbox = (items: LightboxImageItem[], startIdx: number) => {
    setLightboxItems(items);
    setLightboxIndex(startIdx);
    setLightboxOpen(true);
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    try {
      const res = await apiFetch<{ codigo: string; aviso?: string | null; mensagem: string }>(
        "/api/public/eventos/pedidos",
        {
          method: "POST",
          auth: false,
          headers: { "Idempotency-Key": idemp },
          body: {
            nome,
            empresa: empresa || null,
            telefone,
            email,
            tipo_evento: tipoEvento,
            id_sala: idSala ? Number(idSala) : null,
            formato,
            data_evento: dataEvento,
            hora_inicio: `${horaInicio}:00`,
            hora_fim: `${horaFim}:00`,
            n_pessoas: nPessoas,
            servicos,
            mensagem: mensagem || null,
            consentimento,
            idioma: isEn ? "en" : "pt",
            website: honeypot || null,
          },
        }
      );
      setResultado(res);
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao enviar pedido.");
    }
  };

  return (
    <PublicLayout>
      {/* HERO EM DUAS COLUNAS */}
      <section className="bg-ivory-paper border-b border-charcoal/15">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-14 grid grid-cols-1 lg:grid-cols-12 gap-10 items-center">
          <div className="lg:col-span-6 space-y-4">
            <p className="text-xs uppercase tracking-[0.24em] text-gold-dark">
              {isEn ? "Business Centre & Ballroom" : "Business Centre & Salões"}
            </p>
            <h1 className="font-display text-4xl sm:text-5xl text-charcoal">
              {isEn ? "Meetings & Events" : "Reuniões e Eventos"}
            </h1>
            <p className="text-base text-charcoal-muted leading-relaxed">
              {isEn
                ? "Four equipped meeting rooms and our flagship ballroom for up to 220 guests, tailored for conferences, weddings and executive summits in Talatona."
                : "Business Centre com 4 salas de reunião equipadas e capacidade até 220 pessoas, preparadas para conferências, casamentos e encontros corporativos em Talatona."}
            </p>
            <a
              href="#pedir-proposta"
              className="inline-block px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
            >
              {isEn ? "Request proposal" : "Pedir proposta"}
            </a>
          </div>
          <div className="lg:col-span-6">
            <img
              src={heroMeeting}
              alt={getMediaAlt(heroMeeting, i18n.language, "Terraço para eventos ao entardecer")}
              width={900}
              height={600}
              className="w-full h-80 sm:h-96 object-cover rounded-sm border border-gold/25"
            />
          </div>
        </div>
      </section>

      {/* 6 SERVIÇOS (GRELHA 3x2) */}
      <section className="py-20 bg-[#F3EFEA] border-b border-charcoal/10">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-12">
          <h2 className="font-display font-light text-3xl sm:text-4xl text-forest text-center">
            {isEn ? "Our Services" : "Os nossos serviços"}
          </h2>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
            {SERVICOS_EVENTO.map((s) => {
              const media = findMeetingImageByStem(s.imgMatch);
              const imgPath = media?.path ?? "/img/meeting/CREATEMOMENTSTHATINSPIRE.png";
              const title = isEn ? s.en : s.pt;
              const desc = isEn ? s.desc_en : s.desc_pt;
              return (
                <article key={s.id} className="flex flex-col items-center text-center">
                  <div className="w-full aspect-[3/4] overflow-hidden rounded-[12px] bg-ivory-paper">
                    <img
                      src={imgPath}
                      alt={getMediaAlt(imgPath, i18n.language, title)}
                      className="w-full h-full object-cover"
                      loading="lazy"
                    />
                  </div>
                  <h3 className="mt-5 font-display text-xl text-charcoal min-h-[3.25rem] flex items-start justify-center px-2">
                    {title}
                  </h3>
                  <p className="mt-1.5 text-sm leading-relaxed tracking-[0.02em] text-[#4F6358] min-h-[4.5rem] px-2">
                    {desc}
                  </p>
                </article>
              );
            })}
          </div>
        </div>
      </section>

      {/* SALAS E CAPACIDADES (RoomCapacity + RoomMap + TABELA ACESSÍVEL) */}
      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-10">
          <div>
            <p className="text-xs uppercase tracking-[0.22em] text-gold-dark">{isEn ? "Venues" : "Espaços"}</p>
            <h2 className="font-display text-3xl text-charcoal">
              {isEn ? "Rooms & Capacities" : "Salas e Capacidades"}
            </h2>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-8 items-start">
            {[
              {
                key: "capacity",
                media: roomCapacityMedia,
                title: isEn ? "Room capacities" : "Capacidade das salas",
                caption: isEn
                  ? "Seating layouts, area in m² and maximum capacity per room (click to zoom)."
                  : "Montagens, área em m² e lotação máxima por sala (clique para ampliar).",
              },
              {
                key: "map",
                media: roomMapMedia,
                title: isEn ? "Floor plan" : "Planta das salas",
                caption: isEn
                  ? "Layout and circulation across the Business Centre & Esplanada Lounge (click to zoom)."
                  : "Disposição e circulação entre as salas do Business Centre e Esplanada Lounge (clique para ampliar).",
              },
            ].map((card, idx, arr) => {
              const validLightboxItems: LightboxImageItem[] = arr
                .filter((x) => Boolean(x.media))
                .map((x) => ({
                  src: x.media!.path,
                  alt: getMediaAlt(x.media!.path, i18n.language, x.title),
                  title: x.title,
                }));

              return (
                <figure key={card.key} className="space-y-3">
                  <div className="flex items-baseline justify-between">
                    <h3 className="font-display text-xl text-charcoal">{card.title}</h3>
                  </div>
                  {card.media ? (
                    <button
                      type="button"
                      onClick={() => {
                        const lbIdx = validLightboxItems.findIndex((i) => i.src === card.media!.path);
                        openRoomLightbox(validLightboxItems, lbIdx >= 0 ? lbIdx : idx);
                      }}
                      aria-label={`${card.title} — ${isEn ? "Open fullscreen viewer" : "Abrir em ecrã completo"}`}
                      className="block w-full overflow-hidden rounded-sm border border-charcoal/15 bg-ivory-paper p-3 text-left transition-colors hover:border-gold focus:outline-none focus-visible:ring-2 focus-visible:ring-gold"
                    >
                      <img
                        src={card.media.path}
                        alt={getMediaAlt(card.media.path, i18n.language, card.title)}
                        width={card.media.width ?? undefined}
                        height={card.media.height ?? undefined}
                        className="w-full h-80 sm:h-96 object-contain"
                        loading="lazy"
                      />
                    </button>
                  ) : (
                    (import.meta as unknown as { env?: { DEV?: boolean } }).env?.DEV && (
                      <div className="rounded-sm border border-dashed border-amber-700/40 bg-amber-900/5 p-6 text-xs text-amber-900">
                        Imagem em falta em <code>public/img/meeting</code> ({card.title}).
                      </div>
                    )
                  )}
                  <figcaption className="text-xs text-charcoal-muted">{card.caption}</figcaption>
                </figure>
              );
            })}
          </div>

          <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-forest text-ivory text-left text-[11px] uppercase tracking-wider">
                <tr>
                  <th className="px-4 py-3">{isEn ? "Room" : "Sala"}</th>
                  <th className="px-4 py-3">Área</th>
                  <th className="px-4 py-3">{isEn ? "Theatre" : "Teatro"}</th>
                  <th className="px-4 py-3">{isEn ? "Classroom" : "Escola"}</th>
                  <th className="px-4 py-3">{isEn ? "U-Shape" : "Em U"}</th>
                  <th className="px-4 py-3">{isEn ? "Banquet" : "Banquete"}</th>
                  <th className="px-4 py-3">Cocktail</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-charcoal/10">
                {salas.map((s) => (
                  <tr key={s.id_sala}>
                    <td className="px-4 py-3 font-semibold text-charcoal">{s.nome}</td>
                    <td className="px-4 py-3 text-charcoal-muted">{s.area_m2} m²</td>
                    <td className="px-4 py-3">{s.capacidades.teatro ?? "-"}</td>
                    <td className="px-4 py-3">{s.capacidades.escola ?? "-"}</td>
                    <td className="px-4 py-3">{s.capacidades.em_u ?? "-"}</td>
                    <td className="px-4 py-3">{s.capacidades.banquete ?? "-"}</td>
                    <td className="px-4 py-3">{s.capacidades.cocktail ?? "-"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </section>

      <ImageLightbox
        open={lightboxOpen}
        onClose={() => setLightboxOpen(false)}
        images={lightboxItems}
        initialIndex={lightboxIndex}
      />

      {/* FORMULÁRIO PEDIR PROPOSTA */}
      <section id="pedir-proposta" className="py-16">
        <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 space-y-6">
          <h2 className="font-display text-3xl text-charcoal">{isEn ? "Request Proposal" : "Pedir Proposta"}</h2>
          {resultado ? (
            <div className="p-6 bg-emerald-900/10 border border-emerald-900/25 rounded-sm space-y-2">
              <p className="font-semibold text-emerald-900">{resultado.mensagem}</p>
              <p className="text-sm">Código: <strong className="font-mono">{resultado.codigo}</strong></p>
              {resultado.aviso && <p className="text-xs text-amber-800">{resultado.aviso}</p>}
            </div>
          ) : (
            <form onSubmit={handleSubmit} className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-4 text-sm">
              {erro && <div className="p-3 bg-red-900/10 text-red-900 border border-red-900/25 rounded-sm">{erro}</div>}
              <input type="text" tabIndex={-1} autoComplete="off" value={honeypot} onChange={(e) => setHoneypot(e.target.value)} className="hidden" aria-hidden="true" />
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <input required placeholder={isEn ? "Full name" : "Nome"} value={nome} onChange={(e) => setNome(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                <input placeholder={isEn ? "Company (optional)" : "Empresa (opcional)"} value={empresa} onChange={(e) => setEmpresa(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                <input required placeholder={isEn ? "Phone" : "Telefone"} value={telefone} onChange={(e) => setTelefone(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                <input required type="email" placeholder="E-mail" value={email} onChange={(e) => setEmail(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                <select value={tipoEvento} onChange={(e) => setTipoEvento(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm">
                  <option value="conferencia">{isEn ? "Conference" : "Conferência"}</option>
                  <option value="reuniao">{isEn ? "Meeting" : "Reunião"}</option>
                  <option value="casamento">{isEn ? "Wedding" : "Casamento"}</option>
                  <option value="lancamento">{isEn ? "Launch" : "Lançamento"}</option>
                  <option value="outro">{isEn ? "Other" : "Outro"}</option>
                </select>
                <select value={idSala} onChange={(e) => setIdSala(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm">
                  <option value="">{isEn ? "Preferred room (optional)" : "Sala preferida (opcional)"}</option>
                  {salas.map((s) => (
                    <option key={s.id_sala} value={s.id_sala}>{s.nome}</option>
                  ))}
                </select>
                <select value={formato} onChange={(e) => setFormato(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm">
                  <option value="teatro">{isEn ? "Theatre" : "Teatro"}</option>
                  <option value="escola">{isEn ? "Classroom" : "Escola"}</option>
                  <option value="em_u">{isEn ? "U-Shape" : "Em U"}</option>
                  <option value="banquete">{isEn ? "Banquet" : "Banquete"}</option>
                  <option value="cocktail">Cocktail</option>
                </select>
                <input required type="number" min={1} value={nPessoas} onChange={(e) => setNPessoas(Number(e.target.value))} placeholder={isEn ? "Guests" : "Nº de pessoas"} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                <input required type="date" min={minData7d} value={dataEvento} onChange={(e) => setDataEvento(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                <div className="grid grid-cols-2 gap-2">
                  <input required type="time" value={horaInicio} onChange={(e) => setHoraInicio(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                  <input required type="time" value={horaFim} onChange={(e) => setHoraFim(e.target.value)} className="px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-xs">
                {SERVICOS_EVENTO.map((s) => (
                  <label key={s.id} className="flex items-center gap-2 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={servicos.includes(s.id)}
                      onChange={() =>
                        setServicos((prev) =>
                          prev.includes(s.id) ? prev.filter((x) => x !== s.id) : [...prev, s.id]
                        )
                      }
                    />
                    <span>{isEn ? s.en : s.pt}</span>
                  </label>
                ))}
              </div>

              <textarea rows={3} placeholder={isEn ? "Additional details" : "Observações ou necessidades especiais"} value={mensagem} onChange={(e) => setMensagem(e.target.value)} className="w-full px-3 py-2 bg-ivory border border-charcoal/20 rounded-sm" />

              <label className="flex items-center gap-2 text-xs text-charcoal-muted">
                <input type="checkbox" checked={consentimento} onChange={(e) => setConsentimento(e.target.checked)} required />
                <span>{isEn ? "I consent to the processing of my data." : "Autorizo o tratamento dos meus dados para este pedido."}</span>
              </label>

              <button type="submit" className="px-6 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory rounded-sm">
                {isEn ? "Submit proposal request" : "Enviar pedido de proposta"}
              </button>
            </form>
          )}
        </div>
      </section>
    </PublicLayout>
  );
}

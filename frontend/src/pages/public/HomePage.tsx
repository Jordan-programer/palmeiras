import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { ArrowDown, ArrowRight } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type { HotelInfo, PublicTipoQuarto } from "../../shared/types";
import { adicionarDiasISO, formatarKz, hojeISO } from "../../shared/utils/format";
import { SuitePhotoCarousel } from "../../shared/ui/SuitePhotoCarousel";
import { PublicLayout } from "./PublicLayout";

export function HomePage() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();

  const [heroIndex, setHeroIndex] = useState(0);
  const [entrada, setEntrada] = useState(() => hojeISO());
  const [saida, setSaida] = useState(() => adicionarDiasISO(hojeISO(), 2));
  const [hospedes, setHospedes] = useState(2);

  useEffect(() => {
    const timer = window.setInterval(() => {
      setHeroIndex((prev) => (prev === 0 ? 1 : 0));
    }, 6000);
    return () => window.clearInterval(timer);
  }, []);

  const { data: suites = [] } = useQuery({
    queryKey: ["public-quartos"],
    queryFn: () => apiFetch<PublicTipoQuarto[]>("/api/public/quartos", { auth: false }),
  });

  const { data: hotel } = useQuery({
    queryKey: ["public-hotel-info"],
    queryFn: () => apiFetch<HotelInfo>("/api/public/hotel-info", { auth: false }),
  });

  const handleSearch = (e: FormEvent) => {
    e.preventDefault();
    const params = new URLSearchParams({
      entrada,
      saida,
      hospedes: String(hospedes),
    });
    navigate(`/reservar?${params.toString()}`);
  };

  const isEn = i18n.language === "en";

  return (
    <PublicLayout>
      {/* A) HERO A TODA A LARGURA COM TRANSIÇÃO SUAVE */}
      <section className="relative h-[78vh] min-h-[540px] max-h-[760px] w-full overflow-hidden bg-forest-dark">
        <img
          src="/img/hero-por-do-sol.jpg"
          alt="Vista panorâmica ao pôr do sol sobre o Oceano Atlântico no Palmeiras Suite Hotel"
          className={`absolute inset-0 w-full h-full object-cover transition-opacity duration-1000 ${
            heroIndex === 0 ? "opacity-90" : "opacity-0"
          }`}
        />
        <img
          src="/img/fachada.jpg"
          alt="Fachada contemporânea do Palmeiras Suite Hotel em Talatona, Luanda Sul"
          className={`absolute inset-0 w-full h-full object-cover transition-opacity duration-1000 ${
            heroIndex === 1 ? "opacity-90" : "opacity-0"
          }`}
        />
        <div className="absolute inset-0 bg-charcoal/40" />

        <div className="relative z-10 h-full max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col justify-center items-start text-ivory">
          <p className="text-xs uppercase tracking-[0.26em] text-gold-light mb-4">
            {t("home.heroEyebrow")}
          </p>
          <h1 className="font-display text-4xl sm:text-5xl lg:text-6xl font-medium tracking-[0.06em] max-w-3xl leading-[1.08]">
            {t("home.heroTitle")}
          </h1>
          <p className="mt-5 text-base sm:text-lg text-ivory/90 max-w-xl leading-relaxed font-light">
            {t("home.heroSubtitle")}
          </p>
          <a
            href="#missao"
            className="mt-8 inline-flex items-center gap-2.5 px-6 py-2.5 text-xs uppercase tracking-[0.2em] border border-ivory/75 text-ivory hover:bg-ivory hover:text-forest rounded-sm transition-colors"
          >
            <span>{t("home.explore")}</span>
            <ArrowDown className="w-4 h-4" strokeWidth={1.5} />
          </a>
        </div>
      </section>

      {/* BARRA DE PESQUISA DE DISPONIBILIDADE */}
      <section className="bg-ivory-paper border-b border-charcoal/10">
        <form
          onSubmit={handleSearch}
          className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-6 grid grid-cols-1 sm:grid-cols-4 gap-4 items-end"
        >
          <div>
            <label className="block text-[11px] uppercase tracking-[0.18em] text-charcoal-muted mb-1.5">
              {t("home.search.checkin")}
            </label>
            <input
              type="date"
              value={entrada}
              min={hojeISO()}
              onChange={(e) => {
                setEntrada(e.target.value);
                if (e.target.value >= saida) {
                  setSaida(adicionarDiasISO(e.target.value, 1));
                }
              }}
              required
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
          <div>
            <label className="block text-[11px] uppercase tracking-[0.18em] text-charcoal-muted mb-1.5">
              {t("home.search.checkout")}
            </label>
            <input
              type="date"
              value={saida}
              min={adicionarDiasISO(entrada, 1)}
              onChange={(e) => setSaida(e.target.value)}
              required
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
          <div>
            <label className="block text-[11px] uppercase tracking-[0.18em] text-charcoal-muted mb-1.5">
              {t("home.search.guests")}
            </label>
            <select
              value={hospedes}
              onChange={(e) => setHospedes(Number(e.target.value))}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            >
              {[1, 2, 3, 4, 5].map((n) => (
                <option key={n} value={n}>
                  {n} {n === 1 ? t("home.search.guestSingular") : t("home.search.guestPlural")}
                </option>
              ))}
            </select>
          </div>
          <button
            type="submit"
            className="w-full py-2.5 px-4 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm transition-colors"
          >
            {t("home.search.submit")}
          </button>
        </form>
      </section>

      {/* B) A NOSSA MISSÃO */}
      <section id="missao" className="py-20 sm:py-24">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-1 lg:grid-cols-12 gap-12 items-center">
          <div className="lg:col-span-6 space-y-5">
            <p className="text-xs uppercase tracking-[0.24em] text-gold-dark">
              {t("home.mission.eyebrow")}
            </p>
            <h2 className="font-display text-3xl sm:text-4xl text-charcoal leading-tight">
              {t("home.mission.title")}
            </h2>
            <div className="w-16 h-px bg-gold" />
            <p className="text-base text-charcoal-muted leading-relaxed">
              {t("home.mission.body")}
            </p>
            <Link
              to="/sobre"
              className="inline-flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-forest hover:text-gold-dark pt-2"
            >
              <span>{t("home.mission.cta")}</span>
              <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
          <div className="lg:col-span-6">
            <img
              src="/img/terraco.jpg"
              alt="Terraço panorâmico do Palmeiras Suite Hotel"
              className="w-full h-80 sm:h-96 object-cover rounded-sm border border-gold/25"
            />
          </div>
        </div>
      </section>

      {/* C) QUARTOS E SUÍTES (6 TIPOLOGIAS DA API) */}
      <section className="py-20 bg-ivory-warm/70 border-y border-charcoal/10">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="flex flex-col md:flex-row md:items-end justify-between gap-6 mb-12">
            <div className="max-w-xl space-y-2">
              <p className="text-xs uppercase tracking-[0.24em] text-gold-dark">
                {t("home.suites.eyebrow")}
              </p>
              <h2 className="font-display text-3xl sm:text-4xl text-charcoal">
                {t("home.suites.title")}
              </h2>
              <p className="text-sm text-charcoal-muted">{t("home.suites.subtitle")}</p>
            </div>
            <Link
              to="/quartos"
              className="inline-flex items-center gap-2 px-5 py-2.5 text-xs uppercase tracking-[0.18em] border border-forest text-forest hover:bg-forest hover:text-ivory rounded-sm transition-colors self-start"
            >
              <span>{t("home.suites.viewAll")}</span>
              <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>

          {/* Lista editorial assimétrica */}
          <div className="divide-y divide-charcoal/15 border-t border-b border-charcoal/15">
            {suites.map((suite, idx) => (
              <article
                key={suite.id_tipo}
                className="py-8 grid grid-cols-1 md:grid-cols-12 gap-6 items-center"
              >
                <div className={`md:col-span-4 ${idx % 2 === 1 ? "md:order-2" : ""}`}>
                  <SuitePhotoCarousel
                    images={suite.galeria && suite.galeria.length > 0 ? suite.galeria : [suite.imagem]}
                    alt={suite.designacao}
                    className="h-56"
                  />
                </div>
                <div className="md:col-span-5 space-y-2">
                  <p className="text-[11px] uppercase tracking-[0.2em] text-gold-dark">
                    {suite.area_m2 ?? 30} m² · {t("home.suites.capacity", { count: suite.capacidade })}
                    {suite.max_hospedes && suite.max_hospedes > suite.capacidade
                      ? ` (máx. ${suite.max_hospedes})`
                      : ""}
                  </p>
                  <h3 className="font-display text-2xl text-charcoal">{suite.designacao}</h3>
                  {suite.camas_resumo && (
                    <p className="text-xs text-forest">{suite.camas_resumo}</p>
                  )}
                  <p className="text-sm text-charcoal-muted leading-relaxed">{suite.descricao}</p>
                </div>
                <div className="md:col-span-3 md:text-right space-y-3">
                  <div>
                    <span className="block text-[11px] uppercase tracking-widest text-charcoal-subtle">
                      {t("home.suites.from")}
                    </span>
                    <span className="font-display text-2xl text-forest">
                      {formatarKz(suite.preco_baixa)}
                    </span>
                    <span className="text-xs text-charcoal-muted">{t("home.suites.perNight")}</span>
                  </div>
                  <Link
                    to={`/reservar?tipo=${suite.id_tipo}`}
                    className="inline-block text-xs uppercase tracking-[0.16em] text-forest border-b border-gold pb-0.5 hover:text-gold-dark"
                  >
                    {t("rooms.bookThis")}
                  </Link>
                </div>
              </article>
            ))}
          </div>
        </div>
      </section>

      {/* D) RESTAURANTES E BARES (3 BLOCOS COM RITMOS DIFERENTES) */}
      <section className="py-20 sm:py-24">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="mb-14 space-y-2">
            <p className="text-xs uppercase tracking-[0.24em] text-gold-dark">
              {t("home.dining.eyebrow")}
            </p>
            <h2 className="font-display text-3xl sm:text-4xl text-charcoal">
              {t("home.dining.title")}
            </h2>
          </div>

          <div className="space-y-16">
            {(hotel?.espacos_gastronomia ?? []).map((espaco, index) => {
              const nome = isEn ? espaco.nome_en : espaco.nome_pt;
              const tipo = isEn ? espaco.tipo_en : espaco.tipo_pt;
              const desc = isEn ? espaco.descricao_en : espaco.descricao_pt;

              if (index === 0) {
                return (
                  <div
                    key={espaco.id}
                    className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-center"
                  >
                    <div className="lg:col-span-7">
                      <img
                        src={espaco.imagem}
                        alt={nome}
                        className="w-full h-80 sm:h-96 object-cover rounded-sm"
                      />
                    </div>
                    <div className="lg:col-span-5 space-y-4 lg:pl-6">
                      <p className="text-[11px] uppercase tracking-[0.2em] text-gold-dark">{tipo}</p>
                      <h3 className="font-display text-3xl text-charcoal">{nome}</h3>
                      <p className="text-sm text-charcoal-muted leading-relaxed">{desc}</p>
                      <Link
                        to="/restaurantes"
                        className="inline-flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-forest hover:text-gold-dark"
                      >
                        <span>{t("home.dining.learnMore")}</span>
                        <ArrowRight className="w-3.5 h-3.5" />
                      </Link>
                    </div>
                  </div>
                );
              }

              if (index === 1) {
                return (
                  <div
                    key={espaco.id}
                    className="bg-forest text-ivory p-8 sm:p-12 rounded-sm grid grid-cols-1 lg:grid-cols-12 gap-8 items-center"
                  >
                    <div className="lg:col-span-5 space-y-4">
                      <p className="text-[11px] uppercase tracking-[0.2em] text-gold-light">{tipo}</p>
                      <h3 className="font-display text-3xl">{nome}</h3>
                      <p className="text-sm text-ivory/80 leading-relaxed">{desc}</p>
                      <Link
                        to="/restaurantes"
                        className="inline-flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-gold-light hover:text-ivory"
                      >
                        <span>{t("home.dining.learnMore")}</span>
                        <ArrowRight className="w-3.5 h-3.5" />
                      </Link>
                    </div>
                    <div className="lg:col-span-7">
                      <img
                        src={espaco.imagem}
                        alt={nome}
                        className="w-full h-72 sm:h-80 object-cover rounded-sm border border-gold/25"
                      />
                    </div>
                  </div>
                );
              }

              return (
                <div
                  key={espaco.id}
                  className="border border-gold/40 bg-ivory-paper p-6 sm:p-10 grid grid-cols-1 md:grid-cols-12 gap-8 items-center rounded-sm"
                >
                  <div className="md:col-span-4">
                    <img
                      src={espaco.imagem}
                      alt={nome}
                      className="w-full h-56 object-cover rounded-sm"
                    />
                  </div>
                  <div className="md:col-span-8 space-y-3">
                    <div className="flex items-center gap-3">
                      <span className="text-[11px] uppercase tracking-[0.2em] text-gold-dark">
                        {tipo}
                      </span>
                      <span className="px-2 py-0.5 text-[10px] uppercase tracking-widest bg-[#4A2C1D]/15 text-[#4A2C1D] border border-[#4A2C1D]/30 rounded-sm">
                        {isEn ? "Chocolate atelier" : "Atelier de chocolate"}
                      </span>
                    </div>
                    <h3 className="font-display text-2xl sm:text-3xl text-charcoal">{nome}</h3>
                    <p className="text-sm text-charcoal-muted leading-relaxed">{desc}</p>
                    <Link
                      to="/jool"
                      className="inline-flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-[#4A2C1D] hover:text-gold-dark"
                    >
                      <span>{t("home.dining.learnMore")}</span>
                      <ArrowRight className="w-3.5 h-3.5" />
                    </Link>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </section>

      {/* E) DOIS BANNERS DE EXPERIÊNCIAS: VIAGENS E BEM-ESTAR */}
      <section className="grid grid-cols-1 md:grid-cols-2">
        <div className="relative h-96 overflow-hidden group">
          <img
            src="/img/viagens.jpg"
            alt="Viagens e passeios pela costa de Luanda"
            className="w-full h-full object-cover transition-transform duration-700 group-hover:scale-105"
          />
          <div className="absolute inset-0 bg-charcoal/50" />
          <div className="relative z-10 h-full p-8 sm:p-12 flex flex-col justify-end text-ivory">
            <p className="text-[11px] uppercase tracking-[0.24em] text-gold-light">
              {t("home.experiences.travelEyebrow")}
            </p>
            <h3 className="font-display text-3xl mt-1">{t("home.experiences.travelTitle")}</h3>
            <p className="text-sm text-ivory/85 mt-2 max-w-md">{t("home.experiences.travelDesc")}</p>
            <Link
              to="/viagens"
              className="mt-5 inline-flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-gold-light hover:text-ivory"
            >
              <span>{t("home.experiences.travelCta")}</span>
              <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
        </div>

        <div className="relative h-96 overflow-hidden group">
          <img
            src="/img/spa-ginasio.jpg"
            alt="Spa e Ginásio do Palmeiras Suite Hotel"
            className="w-full h-full object-cover transition-transform duration-700 group-hover:scale-105"
          />
          <div className="absolute inset-0 bg-forest/55" />
          <div className="relative z-10 h-full p-8 sm:p-12 flex flex-col justify-end text-ivory">
            <p className="text-[11px] uppercase tracking-[0.24em] text-gold-light">
              {t("home.experiences.wellnessEyebrow")}
            </p>
            <h3 className="font-display text-3xl mt-1">{t("home.experiences.wellnessTitle")}</h3>
            <p className="text-sm text-ivory/85 mt-2 max-w-md">
              {t("home.experiences.wellnessDesc")}
            </p>
            <Link
              to="/spa"
              className="mt-5 inline-flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-gold-light hover:text-ivory"
            >
              <span>{t("home.experiences.wellnessCta")}</span>
              <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
        </div>
      </section>
    </PublicLayout>
  );
}

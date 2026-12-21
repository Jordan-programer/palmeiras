import { useState } from "react";
import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { Comodidade, PublicTipoQuarto } from "../../shared/types";
import { formatarKz } from "../../shared/utils/format";
import { GaleriaQuarto } from "../../shared/ui/SuitePhotoCarousel";
import { PublicLayout } from "./PublicLayout";

export function QuartosPage() {
  const { t, i18n } = useTranslation();
  const isEn = i18n.language === "en";

  const [hospedes, setHospedes] = useState<string>("");
  const [quartosDormir, setQuartosDormir] = useState<string>("");
  const [comodidadesSel, setComodidadesSel] = useState<string[]>([]);

  const { data: comodidades = [] } = useQuery({
    queryKey: ["public-comodidades"],
    queryFn: () => apiFetch<Comodidade[]>("/api/public/comodidades", { auth: false }),
  });

  const qs = new URLSearchParams();
  if (hospedes) qs.set("hospedes", hospedes);
  if (quartosDormir) qs.set("quartos_dormir", quartosDormir);
  if (comodidadesSel.length > 0) qs.set("comodidades", comodidadesSel.join(","));
  const queryStr = qs.toString() ? `?${qs.toString()}` : "";

  const { data: suites = [], isLoading } = useQuery({
    queryKey: ["public-quartos", hospedes, quartosDormir, comodidadesSel],
    queryFn: () => apiFetch<PublicTipoQuarto[]>(`/api/public/quartos${queryStr}`, { auth: false }),
  });

  const toggleComodidade = (codigo: string) => {
    setComodidadesSel((prev) =>
      prev.includes(codigo) ? prev.filter((c) => c !== codigo) : [...prev, codigo]
    );
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">
            {t("home.suites.eyebrow")}
          </p>
          <h1 className="font-display text-4xl sm:text-5xl">{t("rooms.title")}</h1>
          <p className="text-base text-ivory/80 max-w-2xl">{t("rooms.subtitle")}</p>
        </div>
      </section>

      {/* FILTROS */}
      <section className="bg-ivory-paper border-b border-charcoal/10 py-6">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 items-end">
            <div>
              <label className="block text-[11px] uppercase tracking-[0.18em] text-charcoal-muted mb-1">
                {isEn ? "Guests" : "Hóspedes"}
              </label>
              <select
                value={hospedes}
                onChange={(e) => setHospedes(e.target.value)}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              >
                <option value="">{isEn ? "Any capacity" : "Qualquer capacidade"}</option>
                <option value="2">2+ {isEn ? "guests" : "hóspedes"}</option>
                <option value="4">4+ {isEn ? "guests" : "hóspedes"}</option>
                <option value="6">6+ {isEn ? "guests (with sofa beds)" : "hóspedes (com sofás-cama)"}</option>
              </select>
            </div>

            <div>
              <label className="block text-[11px] uppercase tracking-[0.18em] text-charcoal-muted mb-1">
                {isEn ? "Bedrooms" : "Quartos de dormir"}
              </label>
              <select
                value={quartosDormir}
                onChange={(e) => setQuartosDormir(e.target.value)}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              >
                <option value="">{isEn ? "All" : "Todos"}</option>
                <option value="1">1 {isEn ? "bedroom" : "quarto"}</option>
                <option value="2">2 {isEn ? "bedrooms" : "quartos"}</option>
              </select>
            </div>

            <div className="flex justify-end">
              {(hospedes || quartosDormir || comodidadesSel.length > 0) && (
                <button
                  type="button"
                  onClick={() => {
                    setHospedes("");
                    setQuartosDormir("");
                    setComodidadesSel([]);
                  }}
                  className="px-4 py-2 text-xs uppercase tracking-[0.16em] border border-charcoal/25 text-charcoal hover:bg-charcoal/5 rounded-sm"
                >
                  {isEn ? "Clear filters" : "Limpar filtros"}
                </button>
              )}
            </div>
          </div>

          {comodidades.length > 0 && (
            <div className="flex flex-wrap gap-2 pt-1">
              {comodidades.map((c) => {
                const active = comodidadesSel.includes(c.codigo);
                return (
                  <button
                    key={c.codigo}
                    type="button"
                    onClick={() => toggleComodidade(c.codigo)}
                    className={`px-3 py-1 text-xs rounded-sm border transition-colors ${
                      active
                        ? "bg-forest text-ivory border-forest"
                        : "bg-ivory text-charcoal-muted border-charcoal/20 hover:border-gold"
                    }`}
                  >
                    {isEn ? c.nome_en : c.nome_pt}
                  </button>
                );
              })}
            </div>
          )}
        </div>
      </section>

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-14">
          {isLoading && (
            <p className="text-sm text-charcoal-muted">A carregar catálogo de suítes...</p>
          )}

          {!isLoading && suites.length === 0 && (
            <p className="text-sm text-charcoal-muted py-8 text-center">
              {isEn
                ? "No suites match the selected filters."
                : "Nenhuma suíte corresponde aos filtros seleccionados."}
            </p>
          )}

          {suites.map((suite) => {
            const destaques = [
              suite.entrada_privativa && (isEn ? "Private entrance" : "Entrada privativa"),
              suite.varanda && (isEn ? "Balcony" : "Varanda"),
              suite.jacuzzi && "Jacuzzi",
              suite.acesso_lounge_executivo && (isEn ? "Executive lounge" : "Lounge executivo"),
              suite.kitchenette && "Kitchenette",
            ].filter(Boolean) as string[];

            return (
              <article
                key={suite.id_tipo}
                className="grid grid-cols-1 lg:grid-cols-12 gap-8 pb-12 border-b border-charcoal/15 items-start"
              >
                <div className="lg:col-span-5">
                  <GaleriaQuarto
                    tipoId={suite.id_tipo}
                    fotos={suite.fotos}
                    images={suite.galeria && suite.galeria.length > 0 ? suite.galeria : [suite.imagem]}
                    alt={suite.designacao}
                    lang={isEn ? "en" : "pt"}
                    showThumbnails
                  />
                </div>

                <div className="lg:col-span-7 space-y-5">
                  <div className="flex flex-wrap items-baseline justify-between gap-4">
                    <div>
                      <p className="text-[11px] uppercase tracking-[0.2em] text-gold-dark">
                        {suite.area_m2 ?? 30} m² · {suite.n_quartos_dormir ?? 1}{" "}
                        {isEn ? "bedroom(s)" : "quarto(s)"} · {suite.n_casas_banho ?? 1}{" "}
                        {isEn ? "bathroom(s)" : "casa(s) de banho"} ·{" "}
                        {suite.max_hospedes && suite.max_hospedes > suite.capacidade
                          ? isEn
                            ? `up to ${suite.max_hospedes} guests (${suite.capacidade} + ${suite.camas_sofa ?? 0} sofa beds)`
                            : `para ${suite.capacidade} hóspedes (mais ${suite.camas_sofa ?? 0} com sofás-cama)`
                          : t("home.suites.capacity", { count: suite.capacidade })}
                      </p>
                      <h2 className="font-display text-3xl text-charcoal mt-1">
                        {suite.designacao}
                      </h2>
                    </div>
                    <div className="text-right">
                      <span className="block text-[11px] uppercase tracking-widest text-charcoal-subtle">
                        {t("rooms.currentRate")}
                      </span>
                      <span className="font-display text-3xl text-forest">
                        {formatarKz(suite.preco_atual)}
                      </span>
                      <span className="text-xs text-charcoal-muted">{t("home.suites.perNight")}</span>
                    </div>
                  </div>

                  {(suite.camas_resumo || suite.camas_resumo_en) && (
                    <p className="text-xs uppercase tracking-[0.12em] text-forest bg-ivory-paper border border-gold/25 px-3 py-2 rounded-sm inline-block">
                      {isEn ? suite.camas_resumo_en ?? suite.camas_resumo : suite.camas_resumo}
                    </p>
                  )}

                  <p className="text-base text-charcoal-muted leading-relaxed">{suite.descricao}</p>

                  {destaques.length > 0 && (
                    <div className="flex flex-wrap gap-2">
                      {destaques.map((d) => (
                        <span
                          key={d}
                          className="text-[11px] uppercase tracking-[0.14em] px-2.5 py-1 bg-forest/10 text-forest rounded-sm"
                        >
                          {d}
                        </span>
                      ))}
                    </div>
                  )}

                  <div>
                    <h3 className="text-xs uppercase tracking-[0.18em] text-charcoal mb-2">
                      {t("rooms.amenities")}
                    </h3>
                    <ul className="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-sm text-charcoal-muted">
                      {suite.comodidades.map((item) => (
                        <li key={item} className="flex items-center gap-2">
                          <span className="w-1.5 h-1.5 bg-gold rounded-full shrink-0" />
                          <span>{item}</span>
                        </li>
                      ))}
                    </ul>
                  </div>

                  <div className="pt-2 flex flex-wrap items-center justify-between gap-4 border-t border-charcoal/10">
                    <div className="flex items-center gap-6 text-xs text-charcoal-muted">
                      <span>
                        {t("rooms.lowSeason")}:{" "}
                        <strong className="text-charcoal">{formatarKz(suite.preco_baixa)}</strong>
                      </span>
                      <span>
                        {t("rooms.highSeason")}:{" "}
                        <strong className="text-charcoal">{formatarKz(suite.preco_alta)}</strong>
                      </span>
                    </div>

                    <Link
                      to={`/reservar?tipo=${suite.id_tipo}`}
                      className="px-5 py-2.5 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm transition-colors"
                    >
                      {t("rooms.bookSuite")}
                    </Link>
                  </div>
                </div>
              </article>
            );
          })}
        </div>
      </section>
    </PublicLayout>
  );
}

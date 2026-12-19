import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { PublicTipoQuarto } from "../../shared/types";
import { formatarKz } from "../../shared/utils/format";
import { PublicLayout } from "./PublicLayout";

export function QuartosPage() {
  const { t } = useTranslation();

  const { data: suites = [], isLoading } = useQuery({
    queryKey: ["public-quartos"],
    queryFn: () => apiFetch<PublicTipoQuarto[]>("/api/public/quartos", { auth: false }),
  });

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

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-14">
          {isLoading && (
            <p className="text-sm text-charcoal-muted">A carregar catálogo de suítes...</p>
          )}

          {suites.map((suite) => (
            <article
              key={suite.id_tipo}
              className="grid grid-cols-1 lg:grid-cols-12 gap-8 pb-12 border-b border-charcoal/15 items-start"
            >
              <div className="lg:col-span-5">
                <img
                  src={suite.imagem}
                  alt={suite.designacao}
                  className="w-full h-72 sm:h-80 object-cover rounded-sm border border-gold/20"
                />
              </div>

              <div className="lg:col-span-7 space-y-5">
                <div className="flex flex-wrap items-baseline justify-between gap-4">
                  <div>
                    <p className="text-[11px] uppercase tracking-[0.2em] text-gold-dark">
                      {t("home.suites.capacity", { count: suite.capacidade })}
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

                <p className="text-base text-charcoal-muted leading-relaxed">{suite.descricao}</p>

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
                    {t("rooms.bookThis")}
                  </Link>
                </div>
              </div>
            </article>
          ))}
        </div>
      </section>
    </PublicLayout>
  );
}

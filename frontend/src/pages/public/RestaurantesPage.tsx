import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { HotelInfo } from "../../shared/types";
import { PublicLayout } from "./PublicLayout";

export function RestaurantesPage() {
  const { t, i18n } = useTranslation();
  const isEn = i18n.language === "en";

  const { data: hotel } = useQuery({
    queryKey: ["public-hotel-info"],
    queryFn: () => apiFetch<HotelInfo>("/api/public/hotel-info", { auth: false }),
  });

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">
            {t("home.dining.eyebrow")}
          </p>
          <h1 className="font-display text-4xl sm:text-5xl">{t("dining.title")}</h1>
          <p className="text-base text-ivory/80 max-w-2xl">{t("dining.subtitle")}</p>
        </div>
      </section>

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-16">
          {(hotel?.espacos_gastronomia ?? []).map((espaco) => {
            const nome = isEn ? espaco.nome_en : espaco.nome_pt;
            const tipo = isEn ? espaco.tipo_en : espaco.tipo_pt;
            const desc = isEn ? espaco.descricao_en : espaco.descricao_pt;

            return (
              <article
                key={espaco.id}
                className="grid grid-cols-1 lg:grid-cols-12 gap-8 pb-14 border-b border-charcoal/15 items-center"
              >
                <div className="lg:col-span-6">
                  <img
                    src={espaco.imagem}
                    alt={nome}
                    className="w-full h-80 object-cover rounded-sm border border-gold/20"
                  />
                </div>
                <div className="lg:col-span-6 space-y-4">
                  <div className="flex items-center gap-3">
                    <span className="text-xs uppercase tracking-[0.2em] text-gold-dark">{tipo}</span>
                    {espaco.brevemente && (
                      <span className="px-2 py-0.5 text-[10px] uppercase tracking-widest bg-gold/20 text-gold-dark border border-gold/40 rounded-sm">
                        {t("home.dining.comingSoon")}
                      </span>
                    )}
                  </div>
                  <h2 className="font-display text-3xl text-charcoal">{nome}</h2>
                  <p className="text-base text-charcoal-muted leading-relaxed">{desc}</p>
                  <p className="text-sm text-charcoal">
                    <span className="text-xs uppercase tracking-widest text-charcoal-subtle mr-2">
                      {t("dining.schedule")}:
                    </span>
                    <strong>{espaco.horario}</strong>
                  </p>
                </div>
              </article>
            );
          })}
        </div>
      </section>
    </PublicLayout>
  );
}

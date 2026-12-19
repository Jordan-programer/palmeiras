import { useTranslation } from "react-i18next";
import { formatarKz } from "../../shared/utils/format";
import { PublicLayout } from "./PublicLayout";

const TRATAMENTOS = [
  { nome: "Massagem Atlântica de Pedras Quentes", duracao: "75 min", preco: 48000 },
  { nome: "Ritual Botânico de Karité & Baobá", duracao: "60 min", preco: 42000 },
  { nome: "Facial Hidratação Profunda", duracao: "50 min", preco: 38000 },
  { nome: "Circuito Termal & Sauna Seca", duracao: "90 min", preco: 25000 },
];

export function SpaPage() {
  const { t } = useTranslation();

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">
            {t("home.experiences.wellnessEyebrow")}
          </p>
          <h1 className="font-display text-4xl sm:text-5xl">{t("spa.title")}</h1>
          <p className="text-base text-ivory/80 max-w-2xl">{t("spa.subtitle")}</p>
        </div>
      </section>

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-1 lg:grid-cols-12 gap-12">
          <div className="lg:col-span-6 space-y-6">
            <img
              src="/img/spa-ginasio.jpg"
              alt="Spa e Ginásio do Palmeiras Suite Hotel"
              className="w-full h-80 object-cover rounded-sm border border-gold/25"
            />
            <div className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-3">
              <h2 className="font-display text-2xl text-charcoal">{t("spa.accessRules")}</h2>
              <ul className="text-sm text-charcoal-muted space-y-2">
                <li>• Spa: todos os dias das 09:00 às 21:00 (marcação prévia recomendada).</li>
                <li>• Ginásio: acesso livre 24 horas para hóspedes com cartão da suíte.</li>
                <li>• Piscina exterior: das 07:00 às 20:00, com serviço de bar e toalhas.</li>
                <li>• Idade mínima de acesso ao circuito termal: 16 anos.</li>
              </ul>
            </div>
          </div>

          <div className="lg:col-span-6 space-y-6">
            <h2 className="font-display text-3xl text-charcoal">{t("spa.treatments")}</h2>
            <div className="divide-y divide-charcoal/15 border-t border-b border-charcoal/15">
              {TRATAMENTOS.map((item) => (
                <div key={item.nome} className="py-5 flex items-baseline justify-between gap-4">
                  <div>
                    <h3 className="font-display text-xl text-charcoal">{item.nome}</h3>
                    <p className="text-xs uppercase tracking-widest text-charcoal-subtle mt-1">
                      Duração: {item.duracao}
                    </p>
                  </div>
                  <span className="font-display text-xl text-forest shrink-0">
                    {formatarKz(item.preco)}
                  </span>
                </div>
              ))}
            </div>
          </div>
        </div>
      </section>
    </PublicLayout>
  );
}

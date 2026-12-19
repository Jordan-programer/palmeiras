import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import { PublicLayout } from "./PublicLayout";

const ROTEIROS = [
  {
    titulo: "Pôr do Sol no Miradouro da Lua",
    duracao: "Meio dia · Privado",
    descricao:
      "Saída ao final da tarde pela Estrada da Samba com guia local e paragem panorâmica nas falésias esculpidas pelo Atlântico.",
  },
  {
    titulo: "Travessia Privada à Ilha do Mussulo",
    duracao: "Dia inteiro",
    descricao:
      "Embarcação reservada a partir do embarcadouro de Luanda Sul, almoço à beira-mar e regresso ao entardecer.",
  },
  {
    titulo: "Luanda Histórica & Fortaleza de São Miguel",
    duracao: "3 horas · Cultural",
    descricao:
      "Percurso guiado pelo património arquitectónico da Baía de Luanda, Museu de Antropologia e Marginal.",
  },
];

export function ViagensPage() {
  const { t } = useTranslation();
  const [nome, setNome] = useState("");
  const [email, setEmail] = useState("");
  const [mensagem, setMensagem] = useState("");
  const [feedback, setFeedback] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    const res = await apiFetch<{ mensagem: string }>("/api/public/contacto", {
      method: "POST",
      auth: false,
      body: {
        nome,
        email,
        assunto: "Pedido de Informação — Viagens e Passeios",
        mensagem,
      },
    });
    setFeedback(res.mensagem);
    setNome("");
    setEmail("");
    setMensagem("");
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">Concierge</p>
          <h1 className="font-display text-4xl sm:text-5xl">{t("travel.title")}</h1>
          <p className="text-base text-ivory/80 max-w-2xl">{t("travel.subtitle")}</p>
        </div>
      </section>

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-1 lg:grid-cols-12 gap-12">
          <div className="lg:col-span-7 space-y-8">
            <img
              src="/img/viagens.jpg"
              alt="Viagens e experiências em Luanda"
              className="w-full h-72 object-cover rounded-sm border border-gold/20"
            />
            <div className="divide-y divide-charcoal/15 border-t border-b border-charcoal/15">
              {ROTEIROS.map((r) => (
                <div key={r.titulo} className="py-5 space-y-2">
                  <p className="text-[11px] uppercase tracking-widest text-gold-dark">{r.duracao}</p>
                  <h2 className="font-display text-2xl text-charcoal">{r.titulo}</h2>
                  <p className="text-sm text-charcoal-muted leading-relaxed">{r.descricao}</p>
                </div>
              ))}
            </div>
          </div>

          <div className="lg:col-span-5">
            <form
              onSubmit={handleSubmit}
              className="bg-ivory-paper border border-charcoal/15 p-6 sm:p-8 rounded-sm space-y-4"
            >
              <h2 className="font-display text-2xl text-charcoal">{t("travel.inquire")}</h2>
              {feedback && (
                <p className="p-3 text-sm bg-emerald-900/10 border border-emerald-900/25 text-emerald-900 rounded-sm">
                  {feedback}
                </p>
              )}
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  {t("contact.name")}
                </label>
                <input
                  type="text"
                  required
                  value={nome}
                  onChange={(e) => setNome(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  {t("contact.email")}
                </label>
                <input
                  type="email"
                  required
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Experiência pretendida e datas
                </label>
                <textarea
                  rows={4}
                  required
                  value={mensagem}
                  onChange={(e) => setMensagem(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <button
                type="submit"
                className="w-full py-2.5 px-4 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
              >
                {t("contact.send")}
              </button>
            </form>
          </div>
        </div>
      </section>
    </PublicLayout>
  );
}

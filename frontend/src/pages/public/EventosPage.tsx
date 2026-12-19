import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import { PublicLayout } from "./PublicLayout";

const SALAS = [
  {
    nome: "Sala Atlântico",
    area: "180 m²",
    plateia: 140,
    mesaU: 48,
    equipamentos: "Projector 4K, sistema de som Bose, videoconferência, luz natural",
  },
  {
    nome: "Sala Talatona",
    area: "95 m²",
    plateia: 70,
    mesaU: 28,
    equipamentos: "Ecrã LED 85\", quadro interactivo, Wi-Fi dedicado, serviço de coffee-break",
  },
  {
    nome: "Conselho Miradouro",
    area: "42 m²",
    plateia: 20,
    mesaU: 16,
    equipamentos: "Mesa executiva em madeira tropical, áudio integrado, terraço privativo",
  },
];

export function EventosPage() {
  const { t } = useTranslation();
  const [nome, setNome] = useState("");
  const [email, setEmail] = useState("");
  const [assunto, setAssunto] = useState("Pedido de Proposta — Evento Corporativo");
  const [mensagem, setMensagem] = useState("");
  const [feedback, setFeedback] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    setErro(null);
    try {
      const res = await apiFetch<{ mensagem: string }>("/api/public/contacto", {
        method: "POST",
        auth: false,
        body: { nome, email, assunto, mensagem },
      });
      setFeedback(res.mensagem);
      setNome("");
      setEmail("");
      setMensagem("");
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao enviar pedido.");
    }
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">Corporativo & Social</p>
          <h1 className="font-display text-4xl sm:text-5xl">{t("events.title")}</h1>
          <p className="text-base text-ivory/80 max-w-2xl">{t("events.subtitle")}</p>
        </div>
      </section>

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-1 lg:grid-cols-12 gap-12">
          <div className="lg:col-span-7 space-y-8">
            <img
              src="/img/reunioes-eventos.jpg"
              alt="Salas de reuniões e eventos no Palmeiras Suite Hotel"
              className="w-full h-72 object-cover rounded-sm border border-gold/20"
            />
            <div className="divide-y divide-charcoal/15 border-t border-b border-charcoal/15">
              {SALAS.map((sala) => (
                <div key={sala.nome} className="py-5 space-y-2">
                  <div className="flex items-baseline justify-between">
                    <h2 className="font-display text-2xl text-charcoal">{sala.nome}</h2>
                    <span className="text-xs uppercase tracking-widest text-gold-dark">
                      {sala.area}
                    </span>
                  </div>
                  <p className="text-sm text-charcoal-muted">
                    {t("events.theatre")}: <strong>{sala.plateia} lugares</strong> ·{" "}
                    {t("events.uShape")}: <strong>{sala.mesaU} lugares</strong>
                  </p>
                  <p className="text-xs text-charcoal-subtle">
                    {t("events.equipment")}: {sala.equipamentos}
                  </p>
                </div>
              ))}
            </div>
          </div>

          <div className="lg:col-span-5">
            <form
              onSubmit={handleSubmit}
              className="bg-ivory-paper border border-charcoal/15 p-6 sm:p-8 rounded-sm space-y-4"
            >
              <h2 className="font-display text-2xl text-charcoal">{t("events.requestTitle")}</h2>
              {feedback && (
                <p className="p-3 text-sm bg-emerald-900/10 border border-emerald-900/25 text-emerald-900 rounded-sm">
                  {feedback}
                </p>
              )}
              {erro && (
                <p className="p-3 text-sm bg-red-900/10 border border-red-900/25 text-red-900 rounded-sm">
                  {erro}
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
                  {t("contact.subject")}
                </label>
                <input
                  type="text"
                  required
                  value={assunto}
                  onChange={(e) => setAssunto(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Detalhes (data, número de participantes, sala)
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
                {t("events.send")}
              </button>
            </form>
          </div>
        </div>
      </section>
    </PublicLayout>
  );
}

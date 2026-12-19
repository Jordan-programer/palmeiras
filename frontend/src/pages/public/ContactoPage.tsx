import { useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { HotelInfo } from "../../shared/types";
import { PublicLayout } from "./PublicLayout";

export function ContactoPage() {
  const { t } = useTranslation();
  const [nome, setNome] = useState("");
  const [email, setEmail] = useState("");
  const [assunto, setAssunto] = useState("");
  const [mensagem, setMensagem] = useState("");
  const [feedback, setFeedback] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const { data: hotel } = useQuery({
    queryKey: ["public-hotel-info"],
    queryFn: () => apiFetch<HotelInfo>("/api/public/hotel-info", { auth: false }),
  });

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
      setAssunto("");
      setMensagem("");
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Erro ao enviar mensagem.");
    }
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">Talatona · Luanda Sul</p>
          <h1 className="font-display text-4xl sm:text-5xl">{t("contact.title")}</h1>
          <p className="text-base text-ivory/80 max-w-2xl">{t("contact.subtitle")}</p>
        </div>
      </section>

      <section className="py-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-1 lg:grid-cols-12 gap-12">
          <div className="lg:col-span-6 space-y-6">
            <div className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-3 text-sm">
              <h2 className="font-display text-2xl text-charcoal">{t("footer.contacts")}</h2>
              <p className="text-charcoal-muted">
                {hotel?.morada ??
                  "Avenida Pedro de Castro Van-Dúnem Loy, Lote 14, Talatona, Luanda Sul"}
              </p>
              <p>
                Telefone:{" "}
                <strong className="text-charcoal">{hotel?.telefone ?? "+244 222 000 100"}</strong>
              </p>
              <p>
                E-mail:{" "}
                <strong className="text-charcoal">
                  {hotel?.email ?? "reservas@palmeirassuite.ao"}
                </strong>
              </p>
            </div>

            <div className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-2 text-sm text-charcoal-muted">
              <h3 className="font-display text-xl text-charcoal">{t("contact.howToArrive")}</h3>
              <p>
                A 25 minutos do Aeroporto Internacional 4 de Fevereiro e a 10 minutos da zona
                empresarial de Talatona. Serviço de transfer privativo disponível mediante pedido.
              </p>
            </div>

            {/* Mapa placeholder configurável */}
            <div className="h-64 bg-forest-dark/90 border border-gold/30 rounded-sm flex flex-col items-center justify-center text-ivory p-6 text-center">
              <span className="text-xs uppercase tracking-[0.24em] text-gold-light">
                Mapa de Localização (Placeholder)
              </span>
              <p className="font-display text-2xl mt-2">Talatona · Luanda Sul</p>
              <p className="text-xs text-ivory/70 mt-1">
                Coordenadas: {hotel?.coordenadas.lat ?? -8.9167}, {hotel?.coordenadas.lng ?? 13.1833}
              </p>
            </div>
          </div>

          <div className="lg:col-span-6">
            <form
              onSubmit={handleSubmit}
              className="bg-ivory-paper border border-charcoal/15 p-6 sm:p-8 rounded-sm space-y-4"
            >
              <h2 className="font-display text-2xl text-charcoal">{t("contact.formTitle")}</h2>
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
                  {t("contact.message")}
                </label>
                <textarea
                  rows={5}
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

import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiFetch } from "../../shared/api/client";
import type { PublicReservaOut } from "../../shared/types";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { PublicLayout } from "./PublicLayout";

export function ConsultarReservaPage() {
  const { t } = useTranslation();
  const [codigo, setCodigo] = useState("");
  const [verificacao, setVerificacao] = useState("");
  const [resultado, setResultado] = useState<PublicReservaOut | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const handleConsultar = async (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    setResultado(null);
    setLoading(true);
    try {
      const data = await apiFetch<PublicReservaOut>(
        `/api/public/reservas/consultar?codigo=${encodeURIComponent(
          codigo.trim()
        )}&verificacao=${encodeURIComponent(verificacao.trim())}`,
        { auth: false }
      );
      setResultado(data);
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Reserva não encontrada.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-14 border-b border-gold/25">
        <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 space-y-2">
          <h1 className="font-display text-4xl">{t("booking.lookupTitle")}</h1>
          <p className="text-sm text-ivory/80">{t("booking.lookupDesc")}</p>
        </div>
      </section>

      <section className="py-14">
        <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 space-y-8">
          <form
            onSubmit={handleConsultar}
            className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm grid grid-cols-1 sm:grid-cols-3 gap-4 items-end"
          >
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Código (ex: PSH-2026-0001)
              </label>
              <input
                type="text"
                required
                value={codigo}
                onChange={(e) => setCodigo(e.target.value)}
                placeholder="PSH-2026-0001"
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm uppercase"
              />
            </div>
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Apelido ou Telefone
              </label>
              <input
                type="text"
                required
                value={verificacao}
                onChange={(e) => setVerificacao(e.target.value)}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              />
            </div>
            <button
              type="submit"
              disabled={loading}
              className="py-2.5 px-4 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm disabled:opacity-60"
            >
              {loading ? "A procurar..." : t("booking.lookupBtn")}
            </button>
          </form>

          {erro && (
            <div className="p-4 bg-red-900/10 border border-red-900/25 text-red-900 text-sm rounded-sm">
              {erro}
            </div>
          )}

          {resultado && (
            <div className="bg-ivory-paper border border-gold/40 p-6 sm:p-8 rounded-sm space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-4 border-b border-charcoal/10 pb-4">
                <div>
                  <span className="text-[11px] uppercase tracking-widest text-gold-dark">
                    Código
                  </span>
                  <h2 className="font-display text-3xl text-charcoal">{resultado.codigo}</h2>
                </div>
                <StatusBadge estado={resultado.estado} />
              </div>

              <dl className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
                <div>
                  <dt className="text-charcoal-muted">Hóspede</dt>
                  <dd className="font-medium text-charcoal">{resultado.cliente_nome}</dd>
                </div>
                <div>
                  <dt className="text-charcoal-muted">Suíte</dt>
                  <dd className="font-medium text-charcoal">
                    {resultado.tipo_designacao} · Quarto {resultado.quarto_numero}
                  </dd>
                </div>
                <div>
                  <dt className="text-charcoal-muted">Entrada / Saída</dt>
                  <dd className="font-medium text-charcoal">
                    {formatarData(resultado.data_entrada)} — {formatarData(resultado.data_saida)}
                  </dd>
                </div>
                <div>
                  <dt className="text-charcoal-muted">Valor total</dt>
                  <dd className="font-semibold text-forest">{formatarKz(resultado.valor_total)}</dd>
                </div>
              </dl>
            </div>
          )}
        </div>
      </section>
    </PublicLayout>
  );
}

import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type { PainelM1 } from "../../shared/types";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

export function PainelPage() {
  const { data: painel, isLoading } = useQuery({
    queryKey: ["m1-painel"],
    queryFn: () => apiFetch<PainelM1>("/api/reservas/painel"),
  });

  return (
    <ReservasShell pageTitle="Painel de Recepção">
      <div className="space-y-8">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Resumo Operacional de Hoje</h2>
          <p className="text-sm text-charcoal-muted">
            Indicadores de ocupação, chegadas, partidas e reservas por confirmar.
          </p>
        </div>

        {isLoading && <p className="text-sm text-charcoal-muted">A carregar painel...</p>}

        {painel && (
          <>
            {/* Cartões KPI */}
            <div className="grid grid-cols-2 lg:grid-cols-5 gap-4">
              <div className="bg-ivory-paper border border-charcoal/15 p-4 rounded-sm">
                <span className="text-[11px] uppercase tracking-widest text-charcoal-muted">
                  Ocupação Actual
                </span>
                <p className="font-display text-3xl text-forest mt-1">{painel.taxa_ocupacao}%</p>
                <p className="text-xs text-charcoal-subtle mt-1">
                  {painel.ocupados} de {painel.total_quartos} quartos
                </p>
              </div>
              <div className="bg-ivory-paper border border-emerald-900/20 p-4 rounded-sm">
                <span className="text-[11px] uppercase tracking-widest text-emerald-900">
                  Livres
                </span>
                <p className="font-display text-3xl text-emerald-900 mt-1">{painel.livres}</p>
              </div>
              <div className="bg-ivory-paper border border-red-900/20 p-4 rounded-sm">
                <span className="text-[11px] uppercase tracking-widest text-red-900">
                  Ocupados
                </span>
                <p className="font-display text-3xl text-red-900 mt-1">{painel.ocupados}</p>
              </div>
              <div className="bg-ivory-paper border border-amber-800/25 p-4 rounded-sm">
                <span className="text-[11px] uppercase tracking-widest text-amber-900">
                  Por Limpar
                </span>
                <p className="font-display text-3xl text-amber-900 mt-1">{painel.por_limpar}</p>
              </div>
              <div className="bg-ivory-paper border border-gold/40 p-4 rounded-sm">
                <span className="text-[11px] uppercase tracking-widest text-gold-dark">
                  Pendentes
                </span>
                <p className="font-display text-3xl text-charcoal mt-1">
                  {painel.reservas_pendentes}
                </p>
              </div>
            </div>

            {/* Gráfico simples de ocupação da semana */}
            <div className="bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-4">
              <h3 className="font-display text-2xl text-charcoal">
                Previsão de Ocupação — Próximos 7 Dias
              </h3>
              <div className="grid grid-cols-7 gap-3 items-end h-40 pt-4">
                {painel.ocupacao_semana.map((dia) => (
                  <div key={dia.data} className="flex flex-col items-center gap-2 h-full justify-end">
                    <span className="text-xs font-medium text-charcoal">{dia.taxa}%</span>
                    <div className="w-full max-w-[44px] bg-ivory-warm rounded-sm h-24 flex items-end overflow-hidden border border-charcoal/10">
                      <div
                        className="w-full bg-forest transition-all"
                        style={{ height: `${Math.max(4, dia.taxa)}%` }}
                      />
                    </div>
                    <span className="text-[11px] text-charcoal-muted">
                      {formatarData(dia.data).slice(0, 5)}
                    </span>
                  </div>
                ))}
              </div>
            </div>

            {/* Chegadas e Partidas de hoje */}
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
              <div className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-3">
                <h3 className="font-display text-2xl text-charcoal">Chegadas de Hoje</h3>
                {painel.chegadas_hoje.length === 0 ? (
                  <p className="text-sm text-charcoal-muted">Sem chegadas previstas para hoje.</p>
                ) : (
                  <div className="divide-y divide-charcoal/10">
                    {painel.chegadas_hoje.map((r) => (
                      <div key={r.id_reserva} className="py-3 flex items-center justify-between gap-2 text-sm">
                        <div>
                          <p className="font-medium text-charcoal">
                            {r.codigo} · {r.cliente_nome}
                          </p>
                          <p className="text-xs text-charcoal-muted">
                            Quarto {r.quarto_numero} ({r.tipo_designacao}) · {formatarKz(r.valor_total)}
                          </p>
                        </div>
                        <StatusBadge estado={r.estado} />
                      </div>
                    ))}
                  </div>
                )}
              </div>

              <div className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-3">
                <h3 className="font-display text-2xl text-charcoal">Partidas de Hoje</h3>
                {painel.partidas_hoje.length === 0 ? (
                  <p className="text-sm text-charcoal-muted">Sem partidas previstas para hoje.</p>
                ) : (
                  <div className="divide-y divide-charcoal/10">
                    {painel.partidas_hoje.map((r) => (
                      <div key={r.id_reserva} className="py-3 flex items-center justify-between gap-2 text-sm">
                        <div>
                          <p className="font-medium text-charcoal">
                            {r.codigo} · {r.cliente_nome}
                          </p>
                          <p className="text-xs text-charcoal-muted">
                            Quarto {r.quarto_numero} ({r.tipo_designacao})
                          </p>
                        </div>
                        <StatusBadge estado={r.estado} />
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          </>
        )}
      </div>
    </ReservasShell>
  );
}

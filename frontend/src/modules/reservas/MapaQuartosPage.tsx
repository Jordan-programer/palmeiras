import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type { EstadoQuarto, Quarto } from "../../shared/types";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

const CARD_BORDER: Record<EstadoQuarto, string> = {
  livre: "border-emerald-900/35 bg-emerald-900/5",
  ocupado: "border-red-900/35 bg-red-900/5",
  por_limpar: "border-amber-800/40 bg-amber-800/5",
  manutencao: "border-charcoal/35 bg-charcoal/5",
};

export function MapaQuartosPage() {
  const queryClient = useQueryClient();
  const [selecionado, setSelecionado] = useState<Quarto | null>(null);
  const [filtroEstado, setFiltroEstado] = useState<string>("");

  const { data: quartos = [], isLoading } = useQuery({
    queryKey: ["m1-quartos"],
    queryFn: () => apiFetch<Quarto[]>("/api/reservas/quartos"),
  });

  const estadoMutation = useMutation({
    mutationFn: ({ id, estado }: { id: number; estado: EstadoQuarto }) =>
      apiFetch<Quarto>(`/api/reservas/quartos/${id}/estado`, {
        method: "PATCH",
        body: { estado },
      }),
    onSuccess: (updated) => {
      queryClient.invalidateQueries({ queryKey: ["m1-quartos"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setSelecionado(updated);
    },
  });

  const quartosFiltrados = filtroEstado
    ? quartos.filter((q) => q.estado === filtroEstado)
    : quartos;

  const andares = Array.from(new Set(quartosFiltrados.map((q) => q.andar))).sort((a, b) => a - b);

  return (
    <ReservasShell pageTitle="Mapa de Quartos">
      <div className="space-y-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Mapa de Quartos por Andar</h2>
            <p className="text-sm text-charcoal-muted">
              Clique num quarto para consultar os detalhes e alterar rapidamente o estado.
            </p>
          </div>
          <select
            value={filtroEstado}
            onChange={(e) => setFiltroEstado(e.target.value)}
            className="px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
          >
            <option value="">Todos os estados</option>
            <option value="livre">Livre</option>
            <option value="ocupado">Ocupado</option>
            <option value="por_limpar">Por limpar</option>
            <option value="manutencao">Manutenção</option>
          </select>
        </div>

        {isLoading && <p className="text-sm text-charcoal-muted">A carregar mapa de quartos...</p>}

        <div className="space-y-6">
          {andares.map((andar) => (
            <div key={andar} className="space-y-2">
              <h3 className="text-xs uppercase tracking-[0.2em] text-gold-dark font-semibold">
                {andar}º Andar
              </h3>
              <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-6 gap-3">
                {quartosFiltrados
                  .filter((q) => q.andar === andar)
                  .map((q) => (
                    <button
                      key={q.id_quarto}
                      type="button"
                      onClick={() => setSelecionado(q)}
                      className={`text-left p-3 border rounded-sm transition-colors hover:border-gold ${CARD_BORDER[q.estado]}`}
                    >
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-display text-2xl text-charcoal">{q.numero}</span>
                      </div>
                      <p className="text-xs text-charcoal-muted truncate mt-0.5">
                        {q.tipo_designacao}
                      </p>
                      <div className="mt-2">
                        <StatusBadge estado={q.estado} />
                      </div>
                    </button>
                  ))}
              </div>
            </div>
          ))}
        </div>

        {/* Modal de detalhe e acções rápidas */}
        {selecionado && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <div className="w-full max-w-md bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4">
              <div className="flex items-start justify-between">
                <div>
                  <span className="text-xs uppercase tracking-widest text-gold-dark">
                    {selecionado.andar}º Andar
                  </span>
                  <h3 className="font-display text-3xl text-charcoal">
                    Quarto {selecionado.numero}
                  </h3>
                  <p className="text-sm text-charcoal-muted">{selecionado.tipo_designacao}</p>
                  {(selecionado.area_m2 || selecionado.camas_resumo) && (
                    <p className="text-xs text-forest mt-1">
                      {selecionado.area_m2 ? `${selecionado.area_m2} m²` : ""}
                      {selecionado.n_casas_banho ? ` · ${selecionado.n_casas_banho} WC` : ""}
                      {selecionado.camas_resumo ? ` · ${selecionado.camas_resumo}` : ""}
                    </p>
                  )}
                </div>
                <StatusBadge estado={selecionado.estado} />
              </div>

              <div className="border-t border-charcoal/10 pt-4 space-y-2">
                <p className="text-xs uppercase tracking-wider text-charcoal-muted">
                  Alterar estado rápido
                </p>
                <div className="grid grid-cols-2 gap-2">
                  {(["livre", "por_limpar", "manutencao", "ocupado"] as EstadoQuarto[]).map(
                    (est) => (
                      <button
                        key={est}
                        type="button"
                        disabled={estadoMutation.isPending || selecionado.estado === est}
                        onClick={() =>
                          estadoMutation.mutate({ id: selecionado.id_quarto, estado: est })
                        }
                        className="px-3 py-2 text-xs uppercase tracking-wider border border-charcoal/20 hover:border-forest rounded-sm disabled:opacity-45"
                      >
                        {est.replace("_", " ")}
                      </button>
                    )
                  )}
                </div>
              </div>

              <div className="flex justify-end pt-2">
                <button
                  type="button"
                  onClick={() => setSelecionado(null)}
                  className="px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Fechar
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}

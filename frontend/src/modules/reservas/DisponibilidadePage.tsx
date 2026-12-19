import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type { TipoQuarto } from "../../shared/types";
import { adicionarDiasISO, formatarKz, hojeISO } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

interface QuartoDisponivel {
  id_quarto: number;
  numero: string;
  andar: number;
  id_tipo: number;
  tipo_designacao: string;
  capacidade: number;
  estado: string;
  valor_estimado: number;
}

export function DisponibilidadePage() {
  const [entrada, setEntrada] = useState(() => hojeISO());
  const [saida, setSaida] = useState(() => adicionarDiasISO(hojeISO(), 2));
  const [hospedes, setHospedes] = useState(1);
  const [idTipo, setIdTipo] = useState<string>("");

  const { data: tipos = [] } = useQuery({
    queryKey: ["m1-tipos-quarto"],
    queryFn: () => apiFetch<TipoQuarto[]>("/api/reservas/tipos-quarto"),
  });

  const { data: disponiveis = [], isFetching, error } = useQuery({
    queryKey: ["m1-disponibilidade", entrada, saida, hospedes, idTipo],
    queryFn: () => {
      const qs = new URLSearchParams({
        data_entrada: entrada,
        data_saida: saida,
        n_hospedes: String(hospedes),
      });
      if (idTipo) qs.set("id_tipo", idTipo);
      return apiFetch<QuartoDisponivel[]>(`/api/reservas/disponibilidade?${qs.toString()}`);
    },
    enabled: Boolean(entrada && saida && saida > entrada),
  });

  return (
    <ReservasShell pageTitle="Consulta de Disponibilidade">
      <div className="space-y-6">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Disponibilidade de Quartos</h2>
          <p className="text-sm text-charcoal-muted">
            Consulte quartos livres por intervalo de datas, capacidade e tipo de suíte.
          </p>
        </div>

        <div className="bg-ivory-paper border border-charcoal/15 p-4 rounded-sm grid grid-cols-1 sm:grid-cols-4 gap-4">
          <div>
            <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
              Entrada
            </label>
            <input
              type="date"
              value={entrada}
              onChange={(e) => setEntrada(e.target.value)}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
          <div>
            <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
              Saída
            </label>
            <input
              type="date"
              value={saida}
              onChange={(e) => setSaida(e.target.value)}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
          <div>
            <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
              Hóspedes
            </label>
            <input
              type="number"
              min={1}
              max={6}
              value={hospedes}
              onChange={(e) => setHospedes(Number(e.target.value))}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
          <div>
            <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
              Tipo de Suíte
            </label>
            <select
              value={idTipo}
              onChange={(e) => setIdTipo(e.target.value)}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            >
              <option value="">Todos os tipos</option>
              {tipos.map((t) => (
                <option key={t.id_tipo} value={t.id_tipo}>
                  {t.designacao}
                </option>
              ))}
            </select>
          </div>
        </div>

        {isFetching && <p className="text-sm text-charcoal-muted">A pesquisar quartos...</p>}
        {error && (
          <p className="text-sm text-red-900">
            {error instanceof Error ? error.message : "Erro ao consultar disponibilidade."}
          </p>
        )}

        <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
              <tr>
                <th className="px-4 py-3">Quarto</th>
                <th className="px-4 py-3">Andar</th>
                <th className="px-4 py-3">Tipologia</th>
                <th className="px-4 py-3">Capacidade</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3 text-right">Valor Estimado</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-charcoal/10">
              {disponiveis.length === 0 && !isFetching ? (
                <tr>
                  <td colSpan={6} className="px-4 py-6 text-center text-charcoal-muted">
                    Nenhum quarto disponível para os critérios seleccionados.
                  </td>
                </tr>
              ) : (
                disponiveis.map((q) => (
                  <tr key={q.id_quarto} className="hover:bg-ivory/60">
                    <td className="px-4 py-3 font-medium">{q.numero}</td>
                    <td className="px-4 py-3">{q.andar}º</td>
                    <td className="px-4 py-3">{q.tipo_designacao}</td>
                    <td className="px-4 py-3">{q.capacidade}</td>
                    <td className="px-4 py-3">
                      <StatusBadge estado={q.estado} />
                    </td>
                    <td className="px-4 py-3 text-right font-semibold text-forest">
                      {formatarKz(q.valor_estimado)}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    </ReservasShell>
  );
}

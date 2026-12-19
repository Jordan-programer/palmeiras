import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import { useAuth } from "../../shared/auth/AuthContext";
import type { Quarto, Tarifa, TipoQuarto } from "../../shared/types";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

export function QuartosTarifasPage() {
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const podeEditarTarifas = user?.perfil === "gestor" || user?.perfil === "administrador";

  const [editTarifa, setEditTarifa] = useState<Tarifa | null>(null);
  const [novoPreco, setNovoPreco] = useState<number>(0);
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const { data: tipos = [] } = useQuery({
    queryKey: ["m1-tipos-quarto"],
    queryFn: () => apiFetch<TipoQuarto[]>("/api/reservas/tipos-quarto"),
  });

  const { data: quartos = [] } = useQuery({
    queryKey: ["m1-quartos"],
    queryFn: () => apiFetch<Quarto[]>("/api/reservas/quartos"),
  });

  const tarifaMutation = useMutation({
    mutationFn: ({ id, preco }: { id: number; preco: number }) =>
      apiFetch<Tarifa>(`/api/reservas/tarifas/${id}`, {
        method: "PUT",
        body: { preco_noite: preco },
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["m1-tipos-quarto"] });
      setEditTarifa(null);
      setMensagem("Tarifa actualizada com sucesso.");
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao actualizar tarifa."),
  });

  const handleSalvarTarifa = (e: FormEvent) => {
    e.preventDefault();
    if (!editTarifa) return;
    tarifaMutation.mutate({ id: editTarifa.id_tarifa, preco: novoPreco });
  };

  return (
    <ReservasShell pageTitle="Quartos e Tarifas">
      <div className="space-y-8">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Tipologias, Tarifas e Quartos</h2>
          <p className="text-sm text-charcoal-muted">
            Consulte as tipologias de suíte e tarifas por época.{" "}
            {!podeEditarTarifas && "A edição de tarifas é exclusiva para Gestor ou Administrador."}
          </p>
        </div>

        {mensagem && (
          <div className="p-3 text-sm bg-emerald-900/10 border border-emerald-900/25 text-emerald-900 rounded-sm">
            {mensagem}
          </div>
        )}
        {erro && (
          <div className="p-3 text-sm bg-red-900/10 border border-red-900/25 text-red-900 rounded-sm">
            {erro}
          </div>
        )}

        {/* Tipologias e Tarifas */}
        <div className="space-y-4">
          <h3 className="font-display text-2xl text-charcoal">Tipologias e Preçário</h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {tipos.map((t) => (
              <div
                key={t.id_tipo}
                className="bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-3"
              >
                <div className="flex justify-between items-baseline">
                  <h4 className="font-display text-2xl text-charcoal">{t.designacao}</h4>
                  <span className="text-xs uppercase tracking-widest text-gold-dark">
                    Cap. {t.capacidade}
                  </span>
                </div>
                <p className="text-xs text-charcoal-muted">{t.descricao}</p>
                <div className="border-t border-charcoal/10 pt-3 space-y-1.5">
                  {t.tarifas.map((tar) => (
                    <div
                      key={tar.id_tarifa}
                      className="flex items-center justify-between text-xs gap-2"
                    >
                      <span className="text-charcoal-muted">
                        Época <strong className="uppercase">{tar.epoca}</strong> (
                        {formatarData(tar.data_inicio)} – {formatarData(tar.data_fim)})
                      </span>
                      <div className="flex items-center gap-2">
                        <strong className="text-forest">{formatarKz(tar.preco_noite)}</strong>
                        {podeEditarTarifas && (
                          <button
                            type="button"
                            onClick={() => {
                              setEditTarifa(tar);
                              setNovoPreco(tar.preco_noite);
                            }}
                            className="px-2 py-0.5 border border-charcoal/25 hover:border-forest rounded-sm"
                          >
                            Editar
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </div>

        {/* Lista de Quartos */}
        <div className="space-y-3">
          <h3 className="font-display text-2xl text-charcoal">
            Inventário de Quartos ({quartos.length})
          </h3>
          <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
                <tr>
                  <th className="px-4 py-3">Número</th>
                  <th className="px-4 py-3">Andar</th>
                  <th className="px-4 py-3">Tipologia</th>
                  <th className="px-4 py-3">Capacidade</th>
                  <th className="px-4 py-3">Estado</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-charcoal/10">
                {quartos.map((q) => (
                  <tr key={q.id_quarto}>
                    <td className="px-4 py-2.5 font-medium">{q.numero}</td>
                    <td className="px-4 py-2.5">{q.andar}º</td>
                    <td className="px-4 py-2.5">{q.tipo_designacao}</td>
                    <td className="px-4 py-2.5">{q.capacidade}</td>
                    <td className="px-4 py-2.5">
                      <StatusBadge estado={q.estado} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {editTarifa && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleSalvarTarifa}
              className="w-full max-w-sm bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4"
            >
              <h3 className="font-display text-2xl text-charcoal">Editar Tarifa</h3>
              <p className="text-xs text-charcoal-muted">
                Época {editTarifa.epoca.toUpperCase()} ({formatarData(editTarifa.data_inicio)} –{" "}
                {formatarData(editTarifa.data_fim)})
              </p>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Preço por noite (Kz)
                </label>
                <input
                  type="number"
                  min={1000}
                  step={500}
                  required
                  value={novoPreco}
                  onChange={(e) => setNovoPreco(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div className="flex justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setEditTarifa(null)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/25 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Guardar
                </button>
              </div>
            </form>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}

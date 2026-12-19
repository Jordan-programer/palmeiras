import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Printer } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type {
  MetodoPagamento,
  Pagamento,
  PaginatedResponse,
  Reserva,
  TipoPagamento,
} from "../../shared/types";
import { formatarDataHora, formatarKz } from "../../shared/utils/format";
import { ReservasShell } from "./ReservasShell";

export function PagamentosPage() {
  const queryClient = useQueryClient();
  const [page, setPage] = useState(1);
  const [modalNovo, setModalNovo] = useState(false);
  const [recibo, setRecibo] = useState<Pagamento | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  // Novo pagamento
  const [idReserva, setIdReserva] = useState<number>(0);
  const [valor, setValor] = useState<number>(0);
  const [metodo, setMetodo] = useState<MetodoPagamento>("tpa");
  const [tipo, setTipo] = useState<TipoPagamento>("sinal");

  const { data, isLoading } = useQuery({
    queryKey: ["m1-pagamentos", page],
    queryFn: () =>
      apiFetch<PaginatedResponse<Pagamento>>(`/api/reservas/pagamentos?page=${page}&page_size=10`),
  });

  const { data: reservasResp } = useQuery({
    queryKey: ["m1-reservas-pag"],
    queryFn: () => apiFetch<PaginatedResponse<Reserva>>("/api/reservas/reservas?page_size=50"),
  });

  const criarMutation = useMutation({
    mutationFn: (payload: {
      id_reserva: number;
      valor: number;
      metodo: MetodoPagamento;
      tipo: TipoPagamento;
    }) =>
      apiFetch<Pagamento>("/api/reservas/pagamentos", {
        method: "POST",
        body: payload,
      }),
    onSuccess: (pag) => {
      queryClient.invalidateQueries({ queryKey: ["m1-pagamentos"] });
      setModalNovo(false);
      setRecibo(pag);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao registar pagamento."),
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    if (!idReserva || valor <= 0) {
      setErro("Seleccione a reserva e um valor válido.");
      return;
    }
    criarMutation.mutate({ id_reserva: idReserva, valor, metodo, tipo });
  };

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.page_size)) : 1;

  return (
    <ReservasShell pageTitle="Pagamentos e Comprovativos">
      <div className="space-y-6">
        <div className="no-print flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Pagamentos</h2>
            <p className="text-sm text-charcoal-muted">
              Registo de sinais, pagamentos finais e emissão de comprovativo imprimível.
            </p>
          </div>
          <button
            type="button"
            onClick={() => setModalNovo(true)}
            className="px-4 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
          >
            + Registar Pagamento
          </button>
        </div>

        {erro && (
          <div className="p-3 text-sm bg-red-900/10 border border-red-900/25 text-red-900 rounded-sm">
            {erro}
          </div>
        )}

        <div className="no-print bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
              <tr>
                <th className="px-4 py-3">#</th>
                <th className="px-4 py-3">Reserva</th>
                <th className="px-4 py-3">Cliente</th>
                <th className="px-4 py-3">Tipo</th>
                <th className="px-4 py-3">Método</th>
                <th className="px-4 py-3">Data</th>
                <th className="px-4 py-3 text-right">Valor</th>
                <th className="px-4 py-3 text-right">Comprovativo</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-charcoal/10">
              {isLoading && (
                <tr>
                  <td colSpan={8} className="px-4 py-6 text-center text-charcoal-muted">
                    A carregar pagamentos...
                  </td>
                </tr>
              )}
              {data?.items.map((p) => (
                <tr key={p.id_pagamento}>
                  <td className="px-4 py-3">#{p.id_pagamento}</td>
                  <td className="px-4 py-3 font-medium">{p.reserva_codigo ?? "—"}</td>
                  <td className="px-4 py-3">{p.cliente_nome ?? "—"}</td>
                  <td className="px-4 py-3 uppercase text-xs">{p.tipo}</td>
                  <td className="px-4 py-3 uppercase text-xs">{p.metodo}</td>
                  <td className="px-4 py-3 text-xs">{formatarDataHora(p.data_pagamento)}</td>
                  <td className="px-4 py-3 text-right font-semibold text-forest">
                    {formatarKz(p.valor)}
                  </td>
                  <td className="px-4 py-3 text-right">
                    <button
                      type="button"
                      onClick={() => setRecibo(p)}
                      className="inline-flex items-center gap-1 px-2.5 py-1 text-xs border border-charcoal/25 hover:border-forest rounded-sm"
                    >
                      <Printer className="w-3.5 h-3.5" />
                      <span>Ver recibo</span>
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="no-print flex items-center justify-between text-xs text-charcoal-muted">
          <span>Total: {data?.total ?? 0} registo(s)</span>
          <div className="flex items-center gap-2">
            <button
              type="button"
              disabled={page <= 1}
              onClick={() => setPage((p) => p - 1)}
              className="px-3 py-1 border border-charcoal/20 rounded-sm disabled:opacity-40"
            >
              Anterior
            </button>
            <span>
              Página {page} de {totalPages}
            </span>
            <button
              type="button"
              disabled={page >= totalPages}
              onClick={() => setPage((p) => p + 1)}
              className="px-3 py-1 border border-charcoal/20 rounded-sm disabled:opacity-40"
            >
              Seguinte
            </button>
          </div>
        </div>

        {/* Comprovativo imprimível */}
        {recibo && (
          <div className="print-container bg-ivory-paper border border-gold/50 p-6 sm:p-8 rounded-sm space-y-4 max-w-xl">
            <div className="flex items-start justify-between border-b border-charcoal/15 pb-4">
              <div>
                <p className="text-[11px] uppercase tracking-[0.22em] text-gold-dark">
                  Palmeiras Suite Hotel · Talatona
                </p>
                <h3 className="font-display text-2xl text-charcoal">
                  Comprovativo de Pagamento #{recibo.id_pagamento}
                </h3>
              </div>
              <button
                type="button"
                onClick={() => window.print()}
                className="no-print inline-flex items-center gap-1.5 px-3 py-1.5 text-xs bg-forest text-ivory rounded-sm"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>Imprimir</span>
              </button>
            </div>
            <dl className="text-sm space-y-2">
              <div className="flex justify-between">
                <dt className="text-charcoal-muted">Cliente</dt>
                <dd className="font-medium">{recibo.cliente_nome ?? "Hóspede"}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-charcoal-muted">Reserva</dt>
                <dd className="font-medium">{recibo.reserva_codigo ?? "—"}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-charcoal-muted">Tipo / Método</dt>
                <dd className="uppercase text-xs font-medium">
                  {recibo.tipo} · {recibo.metodo}
                </dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-charcoal-muted">Data e Hora</dt>
                <dd>{formatarDataHora(recibo.data_pagamento)}</dd>
              </div>
              <div className="flex justify-between border-t border-charcoal/15 pt-3 items-baseline">
                <dt className="text-xs uppercase tracking-widest text-charcoal-muted">Montante</dt>
                <dd className="font-display text-3xl text-forest">{formatarKz(recibo.valor)}</dd>
              </div>
            </dl>
            <div className="no-print flex justify-end">
              <button
                type="button"
                onClick={() => setRecibo(null)}
                className="text-xs text-charcoal-muted underline"
              >
                Fechar comprovativo
              </button>
            </div>
          </div>
        )}

        {/* Modal Novo Pagamento */}
        {modalNovo && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleSubmit}
              className="w-full max-w-md bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4"
            >
              <h3 className="font-display text-2xl text-charcoal">Registar Pagamento</h3>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Reserva
                </label>
                <select
                  required
                  value={idReserva}
                  onChange={(e) => setIdReserva(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                >
                  <option value={0}>Seleccione a reserva...</option>
                  {reservasResp?.items.map((r) => (
                    <option key={r.id_reserva} value={r.id_reserva}>
                      {r.codigo} — {r.cliente_nome} ({formatarKz(r.valor_total)})
                    </option>
                  ))}
                </select>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Tipo
                  </label>
                  <select
                    value={tipo}
                    onChange={(e) => setTipo(e.target.value as TipoPagamento)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value="sinal">Sinal</option>
                    <option value="final">Final</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Método
                  </label>
                  <select
                    value={metodo}
                    onChange={(e) => setMetodo(e.target.value as MetodoPagamento)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  >
                    <option value="tpa">TPA</option>
                    <option value="numerario">Numerário</option>
                    <option value="transferencia">Transferência</option>
                  </select>
                </div>
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Valor (Kz)
                </label>
                <input
                  type="number"
                  min={100}
                  required
                  value={valor || ""}
                  onChange={(e) => setValor(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div className="flex justify-end gap-3 pt-2">
                <button
                  type="button"
                  onClick={() => setModalNovo(false)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/25 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-5 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Registar
                </button>
              </div>
            </form>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}

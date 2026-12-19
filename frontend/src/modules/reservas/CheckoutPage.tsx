import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Printer } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import type {
  ContaHospedagem,
  Hospedagem,
  MetodoPagamento,
  PaginatedResponse,
} from "../../shared/types";
import { formatarDataHora, formatarKz } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

export function CheckoutPage() {
  const queryClient = useQueryClient();
  const [selecionada, setSelecionada] = useState<number | null>(null);
  const [metodo, setMetodo] = useState<MetodoPagamento>("tpa");
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const { data: hospResp, isLoading } = useQuery({
    queryKey: ["m1-hospedagens-activas"],
    queryFn: () =>
      apiFetch<PaginatedResponse<Hospedagem>>("/api/reservas/hospedagens?estado=activa&page_size=50"),
  });

  const { data: conta } = useQuery({
    queryKey: ["m1-conta-hospedagem", selecionada],
    queryFn: () => apiFetch<ContaHospedagem>(`/api/reservas/hospedagens/${selecionada}/conta`),
    enabled: selecionada !== null,
  });

  const checkoutMutation = useMutation({
    mutationFn: ({ id, metodoPag }: { id: number; metodoPag: MetodoPagamento }) =>
      apiFetch<Hospedagem>(`/api/reservas/hospedagens/${id}/checkout`, {
        method: "POST",
        body: { metodo_pagamento: metodoPag },
      }),
    onSuccess: (h) => {
      queryClient.invalidateQueries({ queryKey: ["m1-hospedagens-activas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setMensagem(
        `Check-out concluído para o Quarto ${h.quarto_numero}. Quarto marcado como "por limpar" e evento emitido.`
      );
      setSelecionada(null);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao encerrar hospedagem."),
  });

  return (
    <ReservasShell pageTitle="Check-out">
      <div className="space-y-6">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Check-out e Encerramento de Conta</h2>
          <p className="text-sm text-charcoal-muted">
            Consulte o resumo de alojamento e consumos, registe o pagamento final e encerre a estadia.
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

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
          {/* Lista de hospedagens activas */}
          <div className="lg:col-span-6 bg-ivory-paper border border-charcoal/15 rounded-sm overflow-hidden">
            <div className="px-4 py-3 bg-ivory-warm border-b border-charcoal/10 text-xs uppercase tracking-wider text-charcoal-muted">
              Hospedagens Activas
            </div>
            {isLoading && <p className="p-4 text-sm text-charcoal-muted">A carregar...</p>}
            {!isLoading && hospResp?.items.length === 0 && (
              <p className="p-4 text-sm text-charcoal-muted">Não existem hospedagens activas.</p>
            )}
            <div className="divide-y divide-charcoal/10">
              {hospResp?.items.map((h) => (
                <button
                  key={h.id_hospedagem}
                  type="button"
                  onClick={() => setSelecionada(h.id_hospedagem)}
                  className={`w-full text-left p-4 flex items-center justify-between gap-3 hover:bg-ivory/80 transition-colors ${
                    selecionada === h.id_hospedagem ? "bg-forest/5 border-l-2 border-forest" : ""
                  }`}
                >
                  <div>
                    <p className="font-medium text-charcoal">
                      Quarto {h.quarto_numero} · {h.cliente_nome}
                    </p>
                    <p className="text-xs text-charcoal-muted">
                      Check-in: {formatarDataHora(h.data_checkin)}
                      {h.reserva_codigo ? ` · ${h.reserva_codigo}` : " · Walk-in"}
                    </p>
                  </div>
                  <StatusBadge estado={h.estado} />
                </button>
              ))}
            </div>
          </div>

          {/* Resumo da conta e acção de check-out */}
          <div className="lg:col-span-6">
            {!conta ? (
              <div className="p-6 bg-ivory-paper border border-charcoal/15 rounded-sm text-sm text-charcoal-muted">
                Seleccione uma hospedagem activa à esquerda para visualizar a conta e efectuar o check-out.
              </div>
            ) : (
              <div className="print-container bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-5">
                <div className="flex items-start justify-between border-b border-charcoal/10 pb-4">
                  <div>
                    <p className="text-[11px] uppercase tracking-widest text-gold-dark">
                      Resumo de Conta
                    </p>
                    <h3 className="font-display text-2xl text-charcoal">
                      Quarto {conta.quarto_numero} — {conta.cliente_nome}
                    </h3>
                  </div>
                  <button
                    type="button"
                    onClick={() => window.print()}
                    className="no-print inline-flex items-center gap-1.5 px-3 py-1.5 text-xs border border-charcoal/25 rounded-sm"
                  >
                    <Printer className="w-3.5 h-3.5" />
                    <span>Imprimir</span>
                  </button>
                </div>

                <dl className="space-y-2 text-sm">
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">Alojamento ({conta.noites} noite(s))</dt>
                    <dd className="font-medium">{formatarKz(conta.valor_alojamento)}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">
                      Consumos Restaurante / Serviços ({conta.consumos.length})
                    </dt>
                    <dd className="font-medium">{formatarKz(conta.total_consumos)}</dd>
                  </div>
                  <div className="flex justify-between border-t border-charcoal/10 pt-2">
                    <dt className="text-charcoal-muted">Total Geral</dt>
                    <dd className="font-semibold">{formatarKz(conta.total_geral)}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">Já pago (Sinais / Adiantamentos)</dt>
                    <dd className="text-emerald-900">- {formatarKz(conta.total_ja_pago)}</dd>
                  </div>
                  <div className="flex justify-between border-t border-charcoal/15 pt-3 items-baseline">
                    <dt className="text-xs uppercase tracking-widest text-charcoal">
                      Saldo a Pagar
                    </dt>
                    <dd className="font-display text-3xl text-forest">
                      {formatarKz(conta.saldo_a_pagar)}
                    </dd>
                  </div>
                </dl>

                <div className="no-print border-t border-charcoal/10 pt-4 space-y-4">
                  <div>
                    <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                      Método de Pagamento Final
                    </label>
                    <select
                      value={metodo}
                      onChange={(e) => setMetodo(e.target.value as MetodoPagamento)}
                      className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                    >
                      <option value="tpa">TPA / Multicaixa</option>
                      <option value="numerario">Numerário (Kz)</option>
                      <option value="transferencia">Transferência Bancária</option>
                    </select>
                  </div>
                  <button
                    type="button"
                    disabled={checkoutMutation.isPending}
                    onClick={() =>
                      checkoutMutation.mutate({ id: conta.id_hospedagem, metodoPag: metodo })
                    }
                    className="w-full py-2.5 px-4 text-xs uppercase tracking-[0.18em] bg-forest text-ivory hover:bg-forest-light rounded-sm disabled:opacity-60"
                  >
                    {checkoutMutation.isPending
                      ? "A encerrar..."
                      : "Registar Pagamento e Concluir Check-out"}
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </ReservasShell>
  );
}

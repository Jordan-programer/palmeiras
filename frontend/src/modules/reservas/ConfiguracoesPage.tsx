import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type { ConfiguracaoHotel } from "../../shared/types";
import { ReservasShell } from "./ReservasShell";

export function ConfiguracoesPage() {
  const queryClient = useQueryClient();
  const [valores, setValores] = useState<Record<string, string>>({});
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const { data: configs = [], isLoading } = useQuery({
    queryKey: ["m1-configuracoes"],
    queryFn: () => apiFetch<ConfiguracaoHotel[]>("/api/reservas/configuracoes"),
  });

  const salvarMutation = useMutation({
    mutationFn: ({ chave, valor }: { chave: string; valor: string }) =>
      apiFetch<ConfiguracaoHotel>(`/api/reservas/configuracoes/${chave}`, {
        method: "PUT",
        body: { valor },
      }),
    onSuccess: (updated) => {
      queryClient.invalidateQueries({ queryKey: ["m1-configuracoes"] });
      setMensagem(`Parâmetro "${updated.chave}" actualizado para "${updated.valor}".`);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao actualizar parâmetro."),
  });

  return (
    <ReservasShell pageTitle="Configurações do Hotel">
      <div className="space-y-6">
        <div>
          <h2 className="font-display text-3xl text-charcoal">Parâmetros de Funcionamento</h2>
          <p className="text-sm text-charcoal-muted">
            Horários, políticas de cancelamento, sinal, taxas, impostos e limites operacionais.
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

        {isLoading && <p className="text-sm text-charcoal-muted">A carregar configurações...</p>}

        <div className="bg-ivory-paper border border-charcoal/15 rounded-sm divide-y divide-charcoal/10">
          {configs.map((cfg) => {
            const valAtual = valores[cfg.chave] ?? cfg.valor;
            return (
              <div
                key={cfg.chave}
                className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-4"
              >
                <div className="space-y-0.5">
                  <p className="text-sm font-semibold text-charcoal">{cfg.chave}</p>
                  <p className="text-xs text-charcoal-muted">{cfg.descricao}</p>
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <input
                    type="text"
                    value={valAtual}
                    onChange={(e) =>
                      setValores((prev) => ({ ...prev, [cfg.chave]: e.target.value }))
                    }
                    className="w-36 px-3 py-1.5 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                  <button
                    type="button"
                    disabled={salvarMutation.isPending || valAtual === cfg.valor}
                    onClick={() => salvarMutation.mutate({ chave: cfg.chave, valor: valAtual })}
                    className="px-3 py-1.5 text-xs uppercase tracking-wider bg-forest text-ivory hover:bg-forest-light rounded-sm disabled:opacity-45"
                  >
                    Guardar
                  </button>
                </div>
              </div>
            );
          })}
        </div>
      </div>
    </ReservasShell>
  );
}

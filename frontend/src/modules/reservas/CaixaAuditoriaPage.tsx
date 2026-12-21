import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import { useAuth } from "../../shared/auth/AuthContext";
import type { FechoCaixa, LogAuditoria } from "../../shared/types";
import { formatarData, formatarDataHora, formatarKz } from "../../shared/utils/format";
import { ReservasShell } from "./ReservasShell";

interface FechoDiaResult {
  data: string;
  reservas_expiradas_canceladas: number;
  reservas_no_show: number;
  hospedagens_checkout_atrasado: number[];
  taxa_ocupacao_pct: number;
  adr: number;
  revpar: number;
}

export function CaixaAuditoriaPage() {
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const isGestorOuAdmin = user?.perfil === "gestor" || user?.perfil === "administrador";

  const [turno, setTurno] = useState<"manha" | "tarde" | "noite">("manha");
  const [totalDeclarado, setTotalDeclarado] = useState<number>(0);
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [resultadoFechoDia, setResultadoFechoDia] = useState<FechoDiaResult | null>(null);

  const { data: fechos = [] } = useQuery({
    queryKey: ["m1-fechos-caixa"],
    queryFn: () => apiFetch<FechoCaixa[]>("/api/reservas/fecho-caixa"),
  });

  const { data: logs = [] } = useQuery({
    queryKey: ["m1-logs-auditoria"],
    queryFn: () => apiFetch<LogAuditoria[]>("/api/reservas/auditoria?limit=30"),
    enabled: isGestorOuAdmin,
  });

  const fecharCaixaMutation = useMutation({
    mutationFn: (payload: { turno: string; total_declarado: number }) =>
      apiFetch<FechoCaixa>("/api/reservas/fecho-caixa", {
        method: "POST",
        body: payload,
      }),
    onSuccess: (f) => {
      queryClient.invalidateQueries({ queryKey: ["m1-fechos-caixa"] });
      setMensagem(
        `Turno "${f.turno}" fechado. Diferença apurada: ${formatarKz(f.diferenca)}.`
      );
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao fechar caixa."),
  });

  const fechoDiaMutation = useMutation({
    mutationFn: () =>
      apiFetch<FechoDiaResult>("/api/reservas/auditoria-nocturna/fecho-dia", {
        method: "POST",
      }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-logs-auditoria"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setResultadoFechoDia(res);
      setMensagem(`Auditoria nocturna concluída para ${formatarData(res.data)}.`);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao executar fecho do dia."),
  });

  const handleFecharTurno = (e: FormEvent) => {
    e.preventDefault();
    fecharCaixaMutation.mutate({ turno, total_declarado: totalDeclarado });
  };

  return (
    <ReservasShell pageTitle="Caixa e Fecho de Dia">
      <div className="space-y-8">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Fecho de Caixa e Auditoria</h2>
            <p className="text-sm text-charcoal-muted">
              Conferência de valores por turno e execução da auditoria nocturna (fecho do dia).
            </p>
          </div>
          {isGestorOuAdmin && (
            <button
              type="button"
              disabled={fechoDiaMutation.isPending}
              onClick={() => fechoDiaMutation.mutate()}
              className="px-4 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm disabled:opacity-60"
            >
              {fechoDiaMutation.isPending ? "A processar..." : "Fechar o Dia (Auditoria Nocturna)"}
            </button>
          )}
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

        {resultadoFechoDia && (
          <div className="bg-ivory-paper border border-gold/40 p-5 rounded-sm grid grid-cols-2 sm:grid-cols-5 gap-4 text-sm">
            <div>
              <span className="text-xs text-charcoal-muted block">Expiradas Canceladas</span>
              <strong className="font-display text-2xl">{resultadoFechoDia.reservas_expiradas_canceladas}</strong>
            </div>
            <div>
              <span className="text-xs text-charcoal-muted block">No-shows</span>
              <strong className="font-display text-2xl">{resultadoFechoDia.reservas_no_show}</strong>
            </div>
            <div>
              <span className="text-xs text-charcoal-muted block">Ocupação</span>
              <strong className="font-display text-2xl text-forest">{resultadoFechoDia.taxa_ocupacao_pct}%</strong>
            </div>
            <div>
              <span className="text-xs text-charcoal-muted block">ADR</span>
              <strong className="font-display text-2xl">{formatarKz(resultadoFechoDia.adr)}</strong>
            </div>
            <div>
              <span className="text-xs text-charcoal-muted block">RevPAR</span>
              <strong className="font-display text-2xl">{formatarKz(resultadoFechoDia.revpar)}</strong>
            </div>
          </div>
        )}

        {/* Fecho de Turno */}
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
          <form
            onSubmit={handleFecharTurno}
            className="lg:col-span-4 bg-ivory-paper border border-charcoal/15 p-5 rounded-sm space-y-4 self-start"
          >
            <h3 className="font-display text-2xl text-charcoal">Fechar o Meu Turno</h3>
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Turno
              </label>
              <select
                value={turno}
                onChange={(e) => setTurno(e.target.value as "manha" | "tarde" | "noite")}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              >
                <option value="manha">Manhã</option>
                <option value="tarde">Tarde</option>
                <option value="noite">Noite</option>
              </select>
            </div>
            <div>
              <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                Total Declarado em Caixa (Kz)
              </label>
              <input
                type="number"
                min={0}
                required
                value={totalDeclarado}
                onChange={(e) => setTotalDeclarado(Number(e.target.value))}
                className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
              />
            </div>
            <button
              type="submit"
              disabled={fecharCaixaMutation.isPending}
              className="w-full py-2 text-xs uppercase tracking-wider bg-forest text-ivory hover:bg-forest-light rounded-sm"
            >
              Registar Fecho de Turno
            </button>
          </form>

          <div className="lg:col-span-8 bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
                <tr>
                  <th className="px-4 py-3">Data</th>
                  <th className="px-4 py-3">Turno</th>
                  <th className="px-4 py-3 text-right">Numerário</th>
                  <th className="px-4 py-3 text-right">TPA</th>
                  <th className="px-4 py-3 text-right">Transf.</th>
                  <th className="px-4 py-3 text-right">Declarado</th>
                  <th className="px-4 py-3 text-right">Diferença</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-charcoal/10">
                {fechos.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="px-4 py-6 text-center text-charcoal-muted">
                      Sem fechos de caixa registados.
                    </td>
                  </tr>
                ) : (
                  fechos.map((f) => (
                    <tr key={f.id}>
                      <td className="px-4 py-2.5">{formatarData(f.data)}</td>
                      <td className="px-4 py-2.5 uppercase text-xs">{f.turno}</td>
                      <td className="px-4 py-2.5 text-right">{formatarKz(f.total_numerario)}</td>
                      <td className="px-4 py-2.5 text-right">{formatarKz(f.total_tpa)}</td>
                      <td className="px-4 py-2.5 text-right">{formatarKz(f.total_transferencia)}</td>
                      <td className="px-4 py-2.5 text-right font-medium">
                        {formatarKz(f.total_declarado)}
                      </td>
                      <td
                        className={`px-4 py-2.5 text-right font-semibold ${
                          f.diferenca === 0 ? "text-emerald-900" : "text-red-900"
                        }`}
                      >
                        {formatarKz(f.diferenca)}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>

        {/* Log de Auditoria (Gestor/Admin) */}
        {isGestorOuAdmin && (
          <div className="space-y-3">
            <h3 className="font-display text-2xl text-charcoal">Registo de Auditoria (Últimas Acções)</h3>
            <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
              <table className="w-full text-xs text-left">
                <thead className="bg-ivory-warm uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
                  <tr>
                    <th className="px-4 py-2.5">Data/Hora</th>
                    <th className="px-4 py-2.5">Acção</th>
                    <th className="px-4 py-2.5">Entidade</th>
                    <th className="px-4 py-2.5">Detalhes</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-charcoal/10">
                  {logs.map((l) => (
                    <tr key={l.id}>
                      <td className="px-4 py-2 whitespace-nowrap">{formatarDataHora(l.data_hora)}</td>
                      <td className="px-4 py-2 font-medium">{l.accao}</td>
                      <td className="px-4 py-2">
                        {l.entidade} {l.id_entidade ? `#${l.id_entidade}` : ""}
                      </td>
                      <td className="px-4 py-2 text-charcoal-muted max-w-md truncate">
                        {l.depois_json ?? l.antes_json ?? "—"}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}

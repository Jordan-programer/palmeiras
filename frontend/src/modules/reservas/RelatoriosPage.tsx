import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Download, Printer } from "lucide-react";
import { apiFetch, getStoredToken } from "../../shared/api/client";
import { adicionarDiasISO, formatarData, formatarKz, hojeISO } from "../../shared/utils/format";
import { ReservasShell } from "./ReservasShell";

interface RelatorioOcupacao {
  data_inicio: string;
  data_fim: string;
  media_taxa: number;
  adr: number;
  revpar: number;
  receita_total_estimada: number;
  reservas_por_origem: Record<string, number>;
  receita_por_metodo: Record<string, number>;
  dias: Array<{
    data: string;
    quartos_ocupados: number;
    total_quartos: number;
    taxa_ocupacao: number;
  }>;
}

export function RelatoriosPage() {
  const [inicio, setInicio] = useState(() => hojeISO());
  const [fim, setFim] = useState(() => adicionarDiasISO(hojeISO(), 6));

  const { data: relatorio, isLoading } = useQuery({
    queryKey: ["m1-relatorio-ocupacao", inicio, fim],
    queryFn: () =>
      apiFetch<RelatorioOcupacao>(
        `/api/reservas/relatorios/ocupacao?data_inicio=${inicio}&data_fim=${fim}`
      ),
    enabled: Boolean(inicio && fim && fim >= inicio),
  });

  const handleExportarCsv = async () => {
    const token = getStoredToken();
    const res = await fetch(
      `/api/reservas/relatorios/reservas.csv?data_inicio=${inicio}&data_fim=${fim}`,
      {
        headers: token ? { Authorization: `Bearer ${token}` } : {},
      }
    );
    if (!res.ok) return;
    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `reservas_${inicio}_${fim}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <ReservasShell pageTitle="Relatórios e Exportação">
      <div className="space-y-6">
        <div className="no-print flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Relatórios de Ocupação</h2>
            <p className="text-sm text-charcoal-muted">
              Taxa de ocupação por período, exportação CSV de reservas e vista de impressão.
            </p>
          </div>
          <div className="flex gap-2">
            <button
              type="button"
              onClick={handleExportarCsv}
              className="inline-flex items-center gap-1.5 px-4 py-2 text-xs uppercase tracking-wider border border-forest text-forest hover:bg-forest hover:text-ivory rounded-sm"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Exportar CSV</span>
            </button>
            <button
              type="button"
              onClick={() => window.print()}
              className="inline-flex items-center gap-1.5 px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory hover:bg-forest-light rounded-sm"
            >
              <Printer className="w-3.5 h-3.5" />
              <span>Imprimir</span>
            </button>
          </div>
        </div>

        <div className="no-print bg-ivory-paper border border-charcoal/15 p-4 rounded-sm grid grid-cols-1 sm:grid-cols-2 gap-4 max-w-lg">
          <div>
            <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
              Data Início
            </label>
            <input
              type="date"
              value={inicio}
              onChange={(e) => setInicio(e.target.value)}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
          <div>
            <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
              Data Fim
            </label>
            <input
              type="date"
              value={fim}
              onChange={(e) => setFim(e.target.value)}
              className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
            />
          </div>
        </div>

        {isLoading && <p className="text-sm text-charcoal-muted">A calcular relatório...</p>}

        {relatorio && (
          <div className="print-container bg-ivory-paper border border-charcoal/15 p-6 rounded-sm space-y-6">
            <div className="flex flex-wrap items-baseline justify-between gap-4 border-b border-charcoal/10 pb-3">
              <h3 className="font-display text-2xl text-charcoal">
                Ocupação de {formatarData(relatorio.data_inicio)} a{" "}
                {formatarData(relatorio.data_fim)}
              </h3>
              <span className="text-sm">
                Média do período:{" "}
                <strong className="text-forest font-display text-2xl">
                  {relatorio.media_taxa}%
                </strong>
              </span>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-sm">
              <div className="p-3 bg-ivory border border-charcoal/10 rounded-sm">
                <span className="text-xs text-charcoal-muted block">ADR (Tarifa Média Diária)</span>
                <strong className="font-display text-2xl text-forest">
                  {formatarKz(relatorio.adr)}
                </strong>
              </div>
              <div className="p-3 bg-ivory border border-charcoal/10 rounded-sm">
                <span className="text-xs text-charcoal-muted block">RevPAR</span>
                <strong className="font-display text-2xl text-forest">
                  {formatarKz(relatorio.revpar)}
                </strong>
              </div>
              <div className="p-3 bg-ivory border border-charcoal/10 rounded-sm">
                <span className="text-xs text-charcoal-muted block">Receita Estimada</span>
                <strong className="font-display text-2xl text-charcoal">
                  {formatarKz(relatorio.receita_total_estimada)}
                </strong>
              </div>
            </div>

            <table className="w-full text-sm text-left">
              <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
                <tr>
                  <th className="px-4 py-2.5">Data</th>
                  <th className="px-4 py-2.5">Quartos Ocupados</th>
                  <th className="px-4 py-2.5">Total Quartos</th>
                  <th className="px-4 py-2.5 text-right">Taxa</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-charcoal/10">
                {relatorio.dias.map((d) => (
                  <tr key={d.data}>
                    <td className="px-4 py-2.5">{formatarData(d.data)}</td>
                    <td className="px-4 py-2.5">{d.quartos_ocupados}</td>
                    <td className="px-4 py-2.5">{d.total_quartos}</td>
                    <td className="px-4 py-2.5 text-right font-medium text-forest">
                      {d.taxa_ocupacao}%
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}

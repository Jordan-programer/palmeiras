import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download } from "lucide-react";
import { apiFetch } from "../../shared/api/client";
import { useAuth } from "../../shared/auth/AuthContext";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { formatarData, formatarKz } from "../../shared/utils/format";
import { ReservasShell } from "./ReservasShell";

type InboxTab = "contacto" | "newsletter" | "jool" | "boutique" | "viagens" | "eventos";

interface InboxItem {
  id?: number;
  Id?: number;
  codigo?: string;
  Codigo?: string;
  nome?: string;
  Nome?: string;
  email?: string;
  Email?: string;
  telefone?: string;
  Telefone?: string;
  assunto?: string;
  Assunto?: string;
  mensagem?: string;
  Mensagem?: string;
  destino?: string;
  Destino?: string;
  tipo?: string;
  Tipo?: string;
  tipoEvento?: string;
  TipoEvento?: string;
  estado?: string;
  Estado?: string;
  total?: number;
  Total?: number;
  notas_internas?: string | null;
  NotasInternas?: string | null;
  data?: string;
  Data?: string;
  dataCriacao?: string;
  DataCriacao?: string;
  dataPretendida?: string;
  DataPretendida?: string;
  dataEvento?: string;
  DataEvento?: string;
  nPessoas?: number;
  NPessoas?: number;
  nViajantes?: number;
  NViajantes?: number;
}

const TRANSICOES: Record<InboxTab, Record<string, string[]>> = {
  contacto: { nova: ["lida"], lida: ["nova"] },
  newsletter: {},
  jool: {
    nova: ["confirmada", "cancelada"],
    confirmada: ["em_preparacao", "cancelada"],
    em_preparacao: ["pronta", "cancelada"],
    pronta: ["entregue", "cancelada"],
    entregue: [],
    cancelada: [],
  },
  boutique: {
    nova: ["confirmada", "cancelada"],
    confirmada: ["realizada", "nao_compareceu", "cancelada"],
    realizada: [],
    nao_compareceu: [],
    cancelada: [],
  },
  viagens: {
    novo: ["em_contacto", "cancelado"],
    em_contacto: ["proposta_enviada", "cancelado"],
    proposta_enviada: ["fechado", "cancelado"],
    fechado: [],
    cancelado: [],
  },
  eventos: {
    novo: ["em_analise", "cancelado"],
    em_analise: ["proposta_enviada", "cancelado"],
    proposta_enviada: ["confirmado", "cancelado"],
    confirmado: [],
    cancelado: [],
  },
};

const TABS: Array<{ id: InboxTab; label: string }> = [
  { id: "contacto", label: "Mensagens de contacto" },
  { id: "newsletter", label: "Newsletter" },
  { id: "jool", label: "Encomendas Jool" },
  { id: "boutique", label: "Marcações Boutique" },
  { id: "viagens", label: "Pedidos de Viagem" },
  { id: "eventos", label: "Pedidos de Eventos" },
];

export function SiteInboxPage() {
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const podeEditar = user?.perfil === "recepcionista" || user?.perfil === "gestor";

  const [tab, setTab] = useState<InboxTab>("jool");
  const [estadoFiltro, setEstadoFiltro] = useState("");
  const [dataInicio, setDataInicio] = useState("");
  const [dataFim, setDataFim] = useState("");
  const [selecionado, setSelecionado] = useState<InboxItem | null>(null);
  const [notas, setNotas] = useState("");
  const [erro, setErro] = useState<string | null>(null);

  const qs = new URLSearchParams();
  if (estadoFiltro) qs.set("estado", estadoFiltro);
  if (dataInicio) qs.set("data_inicio", dataInicio);
  if (dataFim) qs.set("data_fim", dataFim);

  const { data: items = [], isLoading } = useQuery({
    queryKey: ["site-inbox", tab, estadoFiltro, dataInicio, dataFim],
    queryFn: () => apiFetch<InboxItem[]>(`/api/reservas/site-inbox/${tab}?${qs.toString()}`),
  });

  const estadoMutation = useMutation({
    mutationFn: ({ id, estado, notas_internas }: { id: number; estado: string; notas_internas?: string }) =>
      apiFetch(`/api/reservas/site-inbox/${tab}/${id}/estado`, {
        method: "PATCH",
        body: { estado, notas_internas },
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["site-inbox"] });
      queryClient.invalidateQueries({ queryKey: ["m1-inbox-resumo"] });
      setSelecionado(null);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao actualizar estado."),
  });

  const handleExportCsv = async () => {
    const token = localStorage.getItem("hotelgest_token") ?? "";
    const res = await fetch(`/api/reservas/site-inbox/${tab}/csv`, {
      headers: token ? { Authorization: `Bearer ${token}` } : {},
    });
    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `inbox-${tab}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <ReservasShell pageTitle="Pedidos do Site">
      <div className="space-y-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Caixa de Entrada do Site</h2>
            <p className="text-sm text-charcoal-muted">
              Acompanhamento de encomendas Jool, marcações na boutique, roteiros de viagem, eventos, contactos e newsletter.
            </p>
          </div>
          <button
            type="button"
            onClick={handleExportCsv}
            className="inline-flex items-center gap-2 px-4 py-2 text-xs uppercase tracking-wider border border-forest text-forest hover:bg-forest hover:text-ivory rounded-sm"
          >
            <Download className="w-3.5 h-3.5" />
            <span>Exportar CSV</span>
          </button>
        </div>

        {/* Separadores */}
        <div className="flex flex-wrap gap-2 border-b border-charcoal/15 pb-3">
          {TABS.map((t) => (
            <button
              key={t.id}
              type="button"
              onClick={() => {
                setTab(t.id);
                setEstadoFiltro("");
                setSelecionado(null);
              }}
              className={`px-3.5 py-2 text-xs uppercase tracking-wider rounded-sm transition-colors ${
                tab === t.id
                  ? "bg-forest text-ivory"
                  : "bg-ivory-paper border border-charcoal/15 text-charcoal-muted hover:text-charcoal"
              }`}
            >
              {t.label}
            </button>
          ))}
        </div>

        {/* Filtros */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-sm bg-ivory-paper border border-charcoal/15 p-4 rounded-sm">
          <input
            placeholder="Filtrar por estado (ex.: nova, confirmada)"
            value={estadoFiltro}
            onChange={(e) => setEstadoFiltro(e.target.value)}
            className="px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
          />
          <input
            type="date"
            value={dataInicio}
            onChange={(e) => setDataInicio(e.target.value)}
            className="px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
          />
          <input
            type="date"
            value={dataFim}
            onChange={(e) => setDataFim(e.target.value)}
            className="px-3 py-1.5 bg-ivory border border-charcoal/20 rounded-sm"
          />
        </div>

        {erro && (
          <div className="p-3 text-sm bg-red-900/10 border border-red-900/25 text-red-900 rounded-sm">
            {erro}
          </div>
        )}

        {/* Listagem */}
        <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-ivory-warm border-b border-charcoal/10 text-left text-[11px] uppercase tracking-wider text-charcoal-muted">
              <tr>
                <th className="px-4 py-3">Código / ID</th>
                <th className="px-4 py-3">Cliente / E-mail</th>
                <th className="px-4 py-3">Detalhe</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3">Acção</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-charcoal/10">
              {isLoading && (
                <tr>
                  <td colSpan={5} className="px-4 py-6 text-center text-charcoal-muted">
                    A carregar pedidos...
                  </td>
                </tr>
              )}
              {!isLoading && items.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-6 text-center text-charcoal-muted">
                    Sem registos para os filtros seleccionados.
                  </td>
                </tr>
              )}
              {items.map((item, idx) => {
                const id = item.id ?? item.Id ?? idx;
                const codigo = item.codigo ?? item.Codigo ?? `#${id}`;
                const nome = item.nome ?? item.Nome ?? "";
                const email = item.email ?? item.Email ?? "";
                const estado = item.estado ?? item.Estado ?? (tab === "newsletter" ? "activa" : "nova");
                const total = item.total ?? item.Total;
                const detalhe =
                  item.assunto ??
                  item.Assunto ??
                  item.destino ??
                  item.Destino ??
                  item.tipoEvento ??
                  item.TipoEvento ??
                  item.tipo ??
                  item.Tipo ??
                  (total !== undefined ? formatarKz(total) : formatarData(item.data ?? item.Data ?? item.dataCriacao ?? item.DataCriacao ?? ""));

                return (
                  <tr key={`${tab}-${id}`}>
                    <td className="px-4 py-2.5 font-mono text-xs">{codigo}</td>
                    <td className="px-4 py-2.5">
                      <div className="font-medium">{nome || email}</div>
                      {nome && <div className="text-xs text-charcoal-muted">{email}</div>}
                    </td>
                    <td className="px-4 py-2.5 text-xs text-charcoal-muted">{detalhe}</td>
                    <td className="px-4 py-2.5">
                      <StatusBadge estado={estado} />
                    </td>
                    <td className="px-4 py-2.5">
                      {tab !== "newsletter" && (
                        <button
                          type="button"
                          onClick={() => {
                            setSelecionado(item);
                            setNotas(item.notas_internas ?? item.NotasInternas ?? "");
                          }}
                          className="text-xs text-forest underline"
                        >
                          Gerir
                        </button>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        {/* Modal de detalhe e transição */}
        {selecionado && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <div className="w-full max-w-lg bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4">
              <div className="flex justify-between items-start">
                <div>
                  <h3 className="font-display text-2xl text-charcoal">
                    {selecionado.codigo ?? selecionado.Codigo ?? `#${selecionado.id ?? selecionado.Id}`}
                  </h3>
                  <p className="text-xs text-charcoal-muted">
                    {selecionado.nome ?? selecionado.Nome} · {selecionado.email ?? selecionado.Email}
                  </p>
                </div>
                <StatusBadge estado={selecionado.estado ?? selecionado.Estado ?? "nova"} />
              </div>

              {(selecionado.mensagem ?? selecionado.Mensagem) && (
                <p className="text-sm bg-ivory p-3 border border-charcoal/10 rounded-sm">
                  {selecionado.mensagem ?? selecionado.Mensagem}
                </p>
              )}

              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Notas internas
                </label>
                <textarea
                  rows={2}
                  value={notas}
                  onChange={(e) => setNotas(e.target.value)}
                  disabled={!podeEditar}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>

              {podeEditar && (
                <div className="flex flex-wrap gap-2">
                  {(TRANSICOES[tab][selecionado.estado ?? selecionado.Estado ?? "nova"] ?? []).map((prox) => (
                    <button
                      key={prox}
                      type="button"
                      onClick={() =>
                        estadoMutation.mutate({
                          id: selecionado.id ?? selecionado.Id ?? 0,
                          estado: prox,
                          notas_internas: notas,
                        })
                      }
                      className="px-4 py-2 text-xs uppercase tracking-wider bg-forest text-ivory hover:bg-forest-light rounded-sm"
                    >
                      Passar para: {prox}
                    </button>
                  ))}
                </div>
              )}

              <div className="flex justify-end pt-2 border-t border-charcoal/10">
                <button
                  type="button"
                  onClick={() => setSelecionado(null)}
                  className="px-4 py-2 text-xs border border-charcoal/20 rounded-sm"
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

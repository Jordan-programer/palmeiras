import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type {
  Cliente,
  PaginatedResponse,
  Quarto,
  Reserva,
} from "../../shared/types";
import {
  adicionarDiasISO,
  formatarData,
  formatarKz,
  hojeISO,
} from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

export function ReservasPage() {
  const queryClient = useQueryClient();
  const [q, setQ] = useState("");
  const [estado, setEstado] = useState("");
  const [page, setPage] = useState(1);

  const [modalAberto, setModalAberto] = useState(false);
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  // Formulário nova reserva
  const [idCliente, setIdCliente] = useState<number>(0);
  const [idQuarto, setIdQuarto] = useState<number>(0);
  const [dataEntrada, setDataEntrada] = useState(() => hojeISO());
  const [dataSaida, setDataSaida] = useState(() => adicionarDiasISO(hojeISO(), 2));
  const [nHospedes, setNHospedes] = useState(1);

  const { data, isLoading } = useQuery({
    queryKey: ["m1-reservas", q, estado, page],
    queryFn: () => {
      const qs = new URLSearchParams({ page: String(page), page_size: "10" });
      if (q.trim()) qs.set("q", q.trim());
      if (estado) qs.set("estado", estado);
      return apiFetch<PaginatedResponse<Reserva>>(`/api/reservas/reservas?${qs.toString()}`);
    },
  });

  const { data: clientesResp } = useQuery({
    queryKey: ["m1-clientes-select"],
    queryFn: () => apiFetch<PaginatedResponse<Cliente>>("/api/reservas/clientes?page_size=100"),
  });

  const { data: quartos = [] } = useQuery({
    queryKey: ["m1-quartos"],
    queryFn: () => apiFetch<Quarto[]>("/api/reservas/quartos"),
  });

  const criarMutation = useMutation({
    mutationFn: (payload: {
      id_cliente: number;
      id_quarto: number;
      data_entrada: string;
      data_saida: string;
      n_hospedes: number;
    }) =>
      apiFetch<Reserva>("/api/reservas/reservas", {
        method: "POST",
        body: payload,
      }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setModalAberto(false);
      setMensagem(`Reserva ${res.codigo} criada com sucesso.`);
      setErro(null);
    },
    onError: (err) => {
      setErro(err instanceof Error ? err.message : "Erro ao criar reserva.");
    },
  });

  const confirmarMutation = useMutation({
    mutationFn: (id: number) =>
      apiFetch<Reserva>(`/api/reservas/reservas/${id}/confirmar`, { method: "POST" }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setMensagem(`Reserva ${res.codigo} confirmada.`);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao confirmar."),
  });

  const cancelarMutation = useMutation({
    mutationFn: (id: number) =>
      apiFetch<{ mensagem: string }>(`/api/reservas/reservas/${id}/cancelar`, {
        method: "POST",
      }),
    onSuccess: (res) => {
      queryClient.invalidateQueries({ queryKey: ["m1-reservas"] });
      queryClient.invalidateQueries({ queryKey: ["m1-painel-resumo"] });
      setMensagem(res.mensagem);
      setErro(null);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao cancelar."),
  });

  const handleCriar = (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    if (!idCliente || !idQuarto) {
      setErro("Seleccione o cliente e o quarto.");
      return;
    }
    criarMutation.mutate({
      id_cliente: idCliente,
      id_quarto: idQuarto,
      data_entrada: dataEntrada,
      data_saida: dataSaida,
      n_hospedes: nHospedes,
    });
  };

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.page_size)) : 1;

  return (
    <ReservasShell pageTitle="Gestão de Reservas">
      <div className="space-y-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Reservas</h2>
            <p className="text-sm text-charcoal-muted">
              Pesquise, confirme reservas vindas do site, crie ou cancele estadias.
            </p>
          </div>
          <button
            type="button"
            onClick={() => {
              setErro(null);
              setModalAberto(true);
            }}
            className="px-4 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
          >
            + Nova Reserva
          </button>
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

        {/* Filtros */}
        <div className="flex flex-wrap gap-3">
          <input
            type="text"
            value={q}
            onChange={(e) => {
              setQ(e.target.value);
              setPage(1);
            }}
            placeholder="Pesquisar por código, nome ou BI..."
            className="flex-1 min-w-[220px] px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
          />
          <select
            value={estado}
            onChange={(e) => {
              setEstado(e.target.value);
              setPage(1);
            }}
            className="px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
          >
            <option value="">Todos os estados</option>
            <option value="pendente">Pendente</option>
            <option value="confirmada">Confirmada</option>
            <option value="em_curso">Em curso</option>
            <option value="concluida">Concluída</option>
            <option value="cancelada">Cancelada</option>
            <option value="no_show">No-show</option>
          </select>
        </div>

        {/* Tabela */}
        <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
              <tr>
                <th className="px-4 py-3">Código</th>
                <th className="px-4 py-3">Cliente</th>
                <th className="px-4 py-3">Quarto</th>
                <th className="px-4 py-3">Datas</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3 text-right">Total</th>
                <th className="px-4 py-3 text-right">Acções</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-charcoal/10">
              {isLoading && (
                <tr>
                  <td colSpan={7} className="px-4 py-6 text-center text-charcoal-muted">
                    A carregar reservas...
                  </td>
                </tr>
              )}
              {!isLoading && data?.items.length === 0 && (
                <tr>
                  <td colSpan={7} className="px-4 py-6 text-center text-charcoal-muted">
                    Nenhuma reserva encontrada.
                  </td>
                </tr>
              )}
              {data?.items.map((r) => (
                <tr key={r.id_reserva} className="hover:bg-ivory/60">
                  <td className="px-4 py-3 font-medium whitespace-nowrap">{r.codigo}</td>
                  <td className="px-4 py-3">
                    <div>{r.cliente_nome}</div>
                    <div className="text-xs text-charcoal-subtle">{r.cliente_bi}</div>
                  </td>
                  <td className="px-4 py-3">
                    {r.quarto_numero} <span className="text-xs text-charcoal-muted">({r.tipo_designacao})</span>
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap text-xs">
                    {formatarData(r.data_entrada)} → {formatarData(r.data_saida)}
                  </td>
                  <td className="px-4 py-3">
                    <StatusBadge estado={r.estado} />
                  </td>
                  <td className="px-4 py-3 text-right font-medium whitespace-nowrap">
                    {formatarKz(r.valor_total)}
                  </td>
                  <td className="px-4 py-3 text-right space-x-2 whitespace-nowrap">
                    {r.estado === "pendente" && (
                      <button
                        type="button"
                        onClick={() => confirmarMutation.mutate(r.id_reserva)}
                        className="px-2.5 py-1 text-xs border border-emerald-900/40 text-emerald-900 hover:bg-emerald-900/10 rounded-sm"
                      >
                        Confirmar
                      </button>
                    )}
                    {(r.estado === "pendente" || r.estado === "confirmada") && (
                      <button
                        type="button"
                        onClick={() => cancelarMutation.mutate(r.id_reserva)}
                        className="px-2.5 py-1 text-xs border border-red-900/40 text-red-900 hover:bg-red-900/10 rounded-sm"
                      >
                        Cancelar
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Paginação */}
        <div className="flex items-center justify-between text-xs text-charcoal-muted">
          <span>Total: {data?.total ?? 0} reserva(s)</span>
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

        {/* Modal Nova Reserva */}
        {modalAberto && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleCriar}
              className="w-full max-w-lg bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4"
            >
              <h3 className="font-display text-2xl text-charcoal">Nova Reserva</h3>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Cliente
                </label>
                <select
                  required
                  value={idCliente}
                  onChange={(e) => setIdCliente(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                >
                  <option value={0}>Seleccione o cliente...</option>
                  {clientesResp?.items.map((c) => (
                    <option key={c.id_cliente} value={c.id_cliente}>
                      {c.nome} ({c.bi_passaporte})
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Quarto
                </label>
                <select
                  required
                  value={idQuarto}
                  onChange={(e) => setIdQuarto(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                >
                  <option value={0}>Seleccione o quarto...</option>
                  {quartos.map((q) => (
                    <option key={q.id_quarto} value={q.id_quarto}>
                      Quarto {q.numero} — {q.tipo_designacao} (cap. {q.capacidade})
                    </option>
                  ))}
                </select>
              </div>
              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Entrada
                  </label>
                  <input
                    type="date"
                    required
                    value={dataEntrada}
                    onChange={(e) => setDataEntrada(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Saída
                  </label>
                  <input
                    type="date"
                    required
                    value={dataSaida}
                    onChange={(e) => setDataSaida(e.target.value)}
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
                    value={nHospedes}
                    onChange={(e) => setNHospedes(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
              </div>
              <div className="flex justify-end gap-3 pt-2">
                <button
                  type="button"
                  onClick={() => setModalAberto(false)}
                  className="px-4 py-2 text-xs uppercase tracking-wider border border-charcoal/25 rounded-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={criarMutation.isPending}
                  className="px-5 py-2 text-xs uppercase tracking-wider bg-forest text-ivory rounded-sm"
                >
                  Criar Reserva
                </button>
              </div>
            </form>
          </div>
        )}
      </div>
    </ReservasShell>
  );
}

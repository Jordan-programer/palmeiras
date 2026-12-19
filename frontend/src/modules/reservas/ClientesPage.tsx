import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import type { Cliente, Hospedagem, PaginatedResponse, Reserva } from "../../shared/types";
import { formatarData } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/components/StatusBadge";
import { ReservasShell } from "./ReservasShell";

interface HistoricoCliente {
  cliente: Cliente;
  reservas: Reserva[];
  hospedagens: Hospedagem[];
}

export function ClientesPage() {
  const queryClient = useQueryClient();
  const [q, setQ] = useState("");
  const [page, setPage] = useState(1);

  const [modalNovo, setModalNovo] = useState(false);
  const [historicoId, setHistoricoId] = useState<number | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [mensagem, setMensagem] = useState<string | null>(null);

  // Novo cliente
  const [nome, setNome] = useState("");
  const [bi, setBi] = useState("");
  const [nacionalidade, setNacionalidade] = useState("Angolana");
  const [telefone, setTelefone] = useState("");
  const [email, setEmail] = useState("");

  const { data, isLoading } = useQuery({
    queryKey: ["m1-clientes", q, page],
    queryFn: () => {
      const qs = new URLSearchParams({ page: String(page), page_size: "10" });
      if (q.trim()) qs.set("q", q.trim());
      return apiFetch<PaginatedResponse<Cliente>>(`/api/reservas/clientes?${qs.toString()}`);
    },
  });

  const { data: historico } = useQuery({
    queryKey: ["m1-cliente-historico", historicoId],
    queryFn: () => apiFetch<HistoricoCliente>(`/api/reservas/clientes/${historicoId}/historico`),
    enabled: historicoId !== null,
  });

  const criarMutation = useMutation({
    mutationFn: (payload: {
      nome: string;
      bi_passaporte: string;
      nacionalidade: string;
      telefone: string;
      email: string;
    }) =>
      apiFetch<Cliente>("/api/reservas/clientes", {
        method: "POST",
        body: payload,
      }),
    onSuccess: (c) => {
      queryClient.invalidateQueries({ queryKey: ["m1-clientes"] });
      setModalNovo(false);
      setNome("");
      setBi("");
      setTelefone("");
      setEmail("");
      setErro(null);
      setMensagem(`Cliente "${c.nome}" registado.`);
    },
    onError: (err) => setErro(err instanceof Error ? err.message : "Erro ao registar cliente."),
  });

  const handleCriar = (e: FormEvent) => {
    e.preventDefault();
    setErro(null);
    criarMutation.mutate({
      nome,
      bi_passaporte: bi,
      nacionalidade,
      telefone,
      email,
    });
  };

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.page_size)) : 1;

  return (
    <ReservasShell pageTitle="Gestão de Clientes">
      <div className="space-y-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h2 className="font-display text-3xl text-charcoal">Clientes</h2>
            <p className="text-sm text-charcoal-muted">
              Pesquise por nome, BI/Passaporte ou telefone e consulte o histórico de estadias.
            </p>
          </div>
          <button
            type="button"
            onClick={() => {
              setErro(null);
              setModalNovo(true);
            }}
            className="px-4 py-2 text-xs uppercase tracking-[0.16em] bg-forest text-ivory hover:bg-forest-light rounded-sm"
          >
            + Novo Cliente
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

        <input
          type="text"
          value={q}
          onChange={(e) => {
            setQ(e.target.value);
            setPage(1);
          }}
          placeholder="Pesquisar por nome, BI/Passaporte, telefone ou e-mail..."
          className="w-full max-w-md px-3 py-2 text-sm bg-ivory-paper border border-charcoal/20 rounded-sm"
        />

        <div className="bg-ivory-paper border border-charcoal/15 rounded-sm overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead className="bg-ivory-warm text-xs uppercase tracking-wider text-charcoal-muted border-b border-charcoal/10">
              <tr>
                <th className="px-4 py-3">Nome</th>
                <th className="px-4 py-3">BI / Passaporte</th>
                <th className="px-4 py-3">Nacionalidade</th>
                <th className="px-4 py-3">Telefone</th>
                <th className="px-4 py-3">E-mail</th>
                <th className="px-4 py-3 text-right">Histórico</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-charcoal/10">
              {isLoading && (
                <tr>
                  <td colSpan={6} className="px-4 py-6 text-center text-charcoal-muted">
                    A carregar clientes...
                  </td>
                </tr>
              )}
              {!isLoading && data?.items.length === 0 && (
                <tr>
                  <td colSpan={6} className="px-4 py-6 text-center text-charcoal-muted">
                    Nenhum cliente encontrado.
                  </td>
                </tr>
              )}
              {data?.items.map((c) => (
                <tr key={c.id_cliente} className="hover:bg-ivory/60">
                  <td className="px-4 py-3 font-medium">{c.nome}</td>
                  <td className="px-4 py-3">{c.bi_passaporte}</td>
                  <td className="px-4 py-3">{c.nacionalidade}</td>
                  <td className="px-4 py-3">{c.telefone}</td>
                  <td className="px-4 py-3">{c.email}</td>
                  <td className="px-4 py-3 text-right">
                    <button
                      type="button"
                      onClick={() => setHistoricoId(c.id_cliente)}
                      className="px-2.5 py-1 text-xs border border-charcoal/25 hover:border-forest rounded-sm"
                    >
                      Ver estadias
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="flex items-center justify-between text-xs text-charcoal-muted">
          <span>Total: {data?.total ?? 0} cliente(s)</span>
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

        {/* Modal Novo Cliente */}
        {modalNovo && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <form
              onSubmit={handleCriar}
              className="w-full max-w-md bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4"
            >
              <h3 className="font-display text-2xl text-charcoal">Novo Cliente</h3>
              <div>
                <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                  Nome completo
                </label>
                <input
                  type="text"
                  required
                  value={nome}
                  onChange={(e) => setNome(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    BI / Passaporte
                  </label>
                  <input
                    type="text"
                    required
                    value={bi}
                    onChange={(e) => setBi(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Nacionalidade
                  </label>
                  <input
                    type="text"
                    required
                    value={nacionalidade}
                    onChange={(e) => setNacionalidade(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    Telefone
                  </label>
                  <input
                    type="tel"
                    required
                    value={telefone}
                    onChange={(e) => setTelefone(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs uppercase tracking-wider text-charcoal-muted mb-1">
                    E-mail
                  </label>
                  <input
                    type="email"
                    required
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    className="w-full px-3 py-2 text-sm bg-ivory border border-charcoal/20 rounded-sm"
                  />
                </div>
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
                  Guardar
                </button>
              </div>
            </form>
          </div>
        )}

        {/* Modal Histórico */}
        {historicoId !== null && historico && (
          <div className="fixed inset-0 z-50 bg-charcoal/50 flex items-center justify-center p-4">
            <div className="w-full max-w-xl bg-ivory-paper border border-gold/40 p-6 rounded-sm space-y-4 max-h-[80vh] overflow-y-auto">
              <h3 className="font-display text-2xl text-charcoal">
                Histórico — {historico.cliente.nome}
              </h3>
              <div className="space-y-2">
                <p className="text-xs uppercase tracking-widest text-gold-dark">Reservas</p>
                {historico.reservas.length === 0 ? (
                  <p className="text-sm text-charcoal-muted">Sem reservas registadas.</p>
                ) : (
                  historico.reservas.map((r) => (
                    <div
                      key={r.id_reserva}
                      className="p-3 bg-ivory border border-charcoal/10 rounded-sm flex items-center justify-between text-sm"
                    >
                      <span>
                        {r.codigo} · Quarto {r.quarto_numero} ({formatarData(r.data_entrada)} →{" "}
                        {formatarData(r.data_saida)})
                      </span>
                      <StatusBadge estado={r.estado} />
                    </div>
                  ))
                )}
              </div>
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() => setHistoricoId(null)}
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

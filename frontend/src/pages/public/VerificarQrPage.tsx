import { useParams, useSearchParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "../../shared/api/client";
import { formatarData } from "../../shared/utils/format";
import { StatusBadge } from "../../shared/ui/StatusBadge";
import { PublicLayout } from "./PublicLayout";

interface QrPublicoResp {
  valida: boolean;
  codigo: string;
  estado: string;
  data_entrada: string;
  data_saida: string;
  titular_mascarado: string;
  tipo_designacao: string;
  expira_em: string | null;
}

export function VerificarQrPage() {
  const { codigo = "" } = useParams();
  const [searchParams] = useSearchParams();
  const token = searchParams.get("t") ?? "";

  const { data, isLoading, error } = useQuery({
    queryKey: ["public-qr-verify", codigo, token],
    queryFn: () =>
      apiFetch<QrPublicoResp>(
        `/api/public/reservas/verificar?codigo=${encodeURIComponent(
          codigo
        )}&t=${encodeURIComponent(token)}`,
        { auth: false }
      ),
    enabled: Boolean(codigo && token),
  });

  return (
    <PublicLayout>
      <section className="py-16">
        <div className="max-w-lg mx-auto px-4">
          <div className="bg-ivory-paper border border-gold/40 p-8 rounded-sm space-y-5">
            <p className="text-[11px] uppercase tracking-[0.22em] text-gold-dark">
              Verificação de Rótulo · Palmeiras Suite Hotel
            </p>
            <h1 className="font-display text-3xl text-charcoal">Autenticidade da Reserva</h1>

            {isLoading && <p className="text-sm text-charcoal-muted">A verificar assinatura...</p>}
            {error && (
              <div className="p-4 bg-red-900/10 border border-red-900/30 text-red-900 text-sm rounded-sm">
                {error instanceof Error ? error.message : "QR Code inválido."}
              </div>
            )}

            {data && (
              <div className="space-y-4">
                <div className="flex items-center justify-between border-b border-charcoal/10 pb-3">
                  <span className="font-mono text-xl font-bold text-forest">{data.codigo}</span>
                  <StatusBadge estado={data.estado} />
                </div>
                <dl className="text-sm space-y-2">
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">Titular</dt>
                    <dd className="font-medium">{data.titular_mascarado}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">Suíte</dt>
                    <dd className="font-medium">{data.tipo_designacao}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt className="text-charcoal-muted">Estadia</dt>
                    <dd className="font-medium">
                      {formatarData(data.data_entrada)} — {formatarData(data.data_saida)}
                    </dd>
                  </div>
                </dl>
                <p className="text-xs text-charcoal-muted pt-2 border-t border-charcoal/10">
                  {data.valida
                    ? "Reserva autêntica e activa no sistema do hotel."
                    : "Esta reserva não se encontra activa para check-in."}
                </p>
              </div>
            )}
          </div>
        </div>
      </section>
    </PublicLayout>
  );
}

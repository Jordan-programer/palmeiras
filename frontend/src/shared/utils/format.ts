/**
 * Formata valores inteiros em Kwanzas no formato angolano: "45 000 Kz".
 */
export function formatarKz(valor: number): string {
  const inteiro = Math.round(valor);
  const formatado = inteiro
    .toString()
    .replace(/\B(?=(\d{3})+(?!\d))/g, " ");
  return `${formatado} Kz`;
}

export function formatarData(isoDate: string): string {
  if (!isoDate) return "";
  const [ano, mes, dia] = isoDate.split("T")[0].split("-");
  if (!ano || !mes || !dia) return isoDate;
  return `${dia}/${mes}/${ano}`;
}

export function formatarDataHora(isoDateTime: string): string {
  if (!isoDateTime) return "";
  const d = new Date(isoDateTime);
  if (Number.isNaN(d.getTime())) return isoDateTime;
  return d.toLocaleString("pt-AO", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function hojeISO(): string {
  return new Date().toISOString().split("T")[0];
}

export function adicionarDiasISO(isoDate: string, dias: number): string {
  const d = new Date(`${isoDate}T00:00:00`);
  d.setDate(d.getDate() + dias);
  return d.toISOString().split("T")[0];
}

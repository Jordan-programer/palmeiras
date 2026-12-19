/**
 * Mapa único de redirecionamento por perfil (espelho de backend/app/shared/auth/rotas.py).
 */
export const ROTAS_POR_PERFIL: Record<string, string> = {
  administrador: "/admin",
  recepcionista: "/reservas",
  gestor: "/reservas",
  empregado_mesa: "/restaurante",
  cozinha: "/restaurante",
  governanta: "/housekeeping",
  limpeza: "/housekeeping",
  tecnico_manutencao: "/housekeeping",
  gestor_rh: "/rh-financeiro",
  contabilista: "/rh-financeiro",
};

export const PERFIS_MODULO_RESERVAS = ["recepcionista", "gestor", "administrador"];
export const PERFIS_MODULO_RESTAURANTE = ["empregado_mesa", "cozinha", "administrador"];
export const PERFIS_MODULO_HOUSEKEEPING = [
  "governanta",
  "limpeza",
  "tecnico_manutencao",
  "administrador",
];
export const PERFIS_MODULO_RH = ["gestor_rh", "contabilista", "administrador"];

export function obterRotaInicial(perfil: string): string {
  return ROTAS_POR_PERFIL[perfil] ?? "/login";
}

export type EstadoQuarto = "livre" | "ocupado" | "por_limpar" | "manutencao";
export type EstadoReserva =
  | "pendente"
  | "confirmada"
  | "cancelada"
  | "em_curso"
  | "concluida"
  | "no_show";
export type MetodoPagamento = "numerario" | "tpa" | "transferencia";
export type TipoPagamento = "sinal" | "final";

export interface UtilizadorInfo {
  id_utilizador: number;
  id_funcionario: number | null;
  username: string;
  nome_funcionario: string | null;
  perfil: string;
  modulo_acesso: string;
  rota_inicial: string;
  ultimo_login: string | null;
}

export interface LoginResponse {
  access_token: string;
  token_type: string;
  utilizador: UtilizadorInfo;
  rotas_por_perfil: Record<string, string>;
}

export interface EspacoGastronomia {
  id: string;
  nome_pt: string;
  nome_en: string;
  tipo_pt: string;
  tipo_en: string;
  horario: string;
  descricao_pt: string;
  descricao_en: string;
  imagem: string;
  brevemente: boolean;
}

export interface HotelInfo {
  nome: string;
  subtitulo: string;
  morada: string;
  telefone: string;
  telefone_reservas: string;
  email: string;
  email_eventos: string;
  coordenadas: { lat: number; lng: number };
  horario_checkin: string;
  horario_checkout: string;
  moeda: string;
  simbolo_moeda: string;
  redes_sociais: {
    instagram: string;
    linkedin: string;
    facebook: string;
  };
  espacos_gastronomia: EspacoGastronomia[];
}

export interface PublicTipoQuarto {
  id_tipo: number;
  designacao: string;
  descricao: string;
  capacidade: number;
  comodidades: string[];
  imagem: string;
  preco_atual: number;
  preco_baixa: number;
  preco_alta: number;
}

export interface PublicDisponibilidadeItem {
  id_tipo: number;
  designacao: string;
  descricao: string;
  capacidade: number;
  comodidades: string[];
  imagem: string;
  quartos_disponiveis: number;
  noites: number;
  valor_total: number;
}

export interface PublicReservaOut {
  codigo: string;
  estado: EstadoReserva;
  tipo_designacao: string;
  quarto_numero: string;
  data_entrada: string;
  data_saida: string;
  n_hospedes: number;
  valor_total: number;
  cliente_nome: string;
  data_criacao: string;
}

export interface Cliente {
  id_cliente: number;
  nome: string;
  bi_passaporte: string;
  nacionalidade: string;
  telefone: string;
  email: string;
  data_registo: string;
}

export interface Tarifa {
  id_tarifa: number;
  id_tipo: number;
  preco_noite: number;
  data_inicio: string;
  data_fim: string;
  epoca: "baixa" | "alta";
}

export interface TipoQuarto {
  id_tipo: number;
  designacao: string;
  descricao: string;
  capacidade: number;
  comodidades: string;
  imagem: string;
  tarifas: Tarifa[];
}

export interface Quarto {
  id_quarto: number;
  numero: string;
  andar: number;
  id_tipo: number;
  estado: EstadoQuarto;
  tipo_designacao: string | null;
  capacidade: number | null;
}

export interface Reserva {
  id_reserva: number;
  codigo: string;
  id_cliente: number;
  cliente_nome: string | null;
  cliente_bi: string | null;
  id_quarto: number;
  quarto_numero: string | null;
  tipo_designacao: string | null;
  data_entrada: string;
  data_saida: string;
  n_hospedes: number;
  estado: EstadoReserva;
  valor_total: number;
  data_criacao: string;
  id_funcionario: number | null;
}

export interface Hospedagem {
  id_hospedagem: number;
  id_reserva: number | null;
  reserva_codigo: string | null;
  id_cliente: number;
  cliente_nome: string | null;
  id_quarto: number;
  quarto_numero: string | null;
  tipo_designacao: string | null;
  data_checkin: string;
  data_checkout: string | null;
  estado: "activa" | "encerrada";
  id_funcionario: number;
}

export interface ConsumoItem {
  descricao: string;
  quantidade: number;
  valor_unitario: number;
  subtotal: number;
  data: string;
}

export interface ContaHospedagem {
  id_hospedagem: number;
  quarto_numero: string;
  cliente_nome: string;
  noites: number;
  valor_alojamento: number;
  consumos: ConsumoItem[];
  total_consumos: number;
  total_ja_pago: number;
  total_geral: number;
  saldo_a_pagar: number;
}

export interface Pagamento {
  id_pagamento: number;
  id_reserva: number | null;
  reserva_codigo: string | null;
  id_hospedagem: number | null;
  cliente_nome: string | null;
  valor: number;
  metodo: MetodoPagamento;
  tipo: TipoPagamento;
  data_pagamento: string;
  id_funcionario: number;
}

export interface PaginatedResponse<T> {
  items: T[];
  total: number;
  page: number;
  page_size: number;
}

export interface PainelM1 {
  total_quartos: number;
  livres: number;
  ocupados: number;
  por_limpar: number;
  manutencao: number;
  reservas_pendentes: number;
  taxa_ocupacao: number;
  chegadas_hoje: Reserva[];
  partidas_hoje: Reserva[];
  ocupacao_semana: Array<{
    data: string;
    ocupados: number;
    taxa: number;
  }>;
}

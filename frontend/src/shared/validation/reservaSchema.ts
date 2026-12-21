import { z } from "zod";

export const PAISES_LISTA = [
  "Angolana",
  "Portuguesa",
  "Brasileira",
  "Moçambicana",
  "Cabo-verdiana",
  "Sul-africana",
  "Francesa",
  "Espanhola",
  "Britânica",
  "Americana",
  "Outra",
] as const;

export const estadiaPreferenciasSchema = z
  .object({
    data_entrada: z.string().min(1, "Indique a data de entrada."),
    data_saida: z.string().min(1, "Indique a data de saída."),
    n_adultos: z.number().int().min(1, "Pelo menos 1 adulto é obrigatório.").max(10),
    n_criancas: z.number().int().min(0).max(8),
    criancas_idades: z.array(z.number().int().min(0, "Idade mínima 0").max(17, "Idade máxima 17")),
    hora_chegada_prevista: z.string().optional(),
    cama_extra: z.boolean(),
    berco: z.boolean(),
    andar: z.enum(["alto", "baixo", "indiferente"]),
    nao_fumador: z.boolean(),
    transfer_aeroporto: z.boolean(),
    voo_numero: z.string().max(40).optional(),
    voo_hora_chegada: z.string().optional(),
    pedidos_especiais: z
      .string()
      .max(300, "Máximo de 300 caracteres.")
      .optional(),
  })
  .superRefine((data, ctx) => {
    if (data.data_saida <= data.data_entrada) {
      ctx.addIssue({
        code: z.ZodIssueCode.custom,
        path: ["data_saida"],
        message: "A data de saída deve ser posterior à data de entrada.",
      });
    }
    if (data.criancas_idades.length !== data.n_criancas) {
      ctx.addIssue({
        code: z.ZodIssueCode.custom,
        path: ["criancas_idades"],
        message: `Indique a idade de todas as ${data.n_criancas} criança(s).`,
      });
    }
    if (data.transfer_aeroporto) {
      if (!data.voo_numero?.trim()) {
        ctx.addIssue({
          code: z.ZodIssueCode.custom,
          path: ["voo_numero"],
          message: "Indique o número do voo para o transfer.",
        });
      }
      if (!data.voo_hora_chegada?.trim()) {
        ctx.addIssue({
          code: z.ZodIssueCode.custom,
          path: ["voo_hora_chegada"],
          message: "Indique a hora prevista de chegada do voo.",
        });
      }
    }
  });

export const hospedeTitularSchema = z.object({
  nome: z
    .string()
    .trim()
    .refine((v) => v.split(/\s+/).length >= 2, "Indique o nome completo (mínimo 2 palavras).")
    .refine((v) => !/\d/.test(v), "O nome não pode conter números."),
  tipo_documento: z.enum(["BI", "passaporte", "outro"]),
  bi_passaporte: z.string().trim().min(4, "Documento obrigatório (mínimo 4 caracteres).").max(60),
  nacionalidade: z.string().trim().min(2, "Seleccione a nacionalidade."),
  data_nascimento: z
    .string()
    .min(1, "Data de nascimento obrigatória.")
    .refine((val) => {
      const nasc = new Date(`${val}T00:00:00`);
      if (Number.isNaN(nasc.getTime())) return false;
      const hoje = new Date();
      let idade = hoje.getFullYear() - nasc.getFullYear();
      const m = hoje.getMonth() - nasc.getMonth();
      if (m < 0 || (m === 0 && hoje.getDate() < nasc.getDate())) idade--;
      return idade >= 18;
    }, "O hóspede titular deve ter 18 anos ou mais."),
  telefone: z
    .string()
    .trim()
    .refine((v) => v.replace(/\D/g, "").length >= 8, "Indique um telefone válido (mínimo 8 dígitos)."),
  email: z.string().trim().email("Indique um e-mail válido."),
  cidade_residencia: z.string().optional(),
  pais_residencia: z.string().optional(),
  empresa: z.string().optional(),
  nif: z.string().optional(),
  aceite_politica: z.literal(true, {
    message: "Deve aceitar a política de cancelamento.",
  }),
  aceite_dados: z.literal(true, {
    message: "Deve autorizar o tratamento dos dados pessoais.",
  }),
});

export type EstadiaPreferenciasForm = z.infer<typeof estadiaPreferenciasSchema>;
export type HospedeTitularForm = z.infer<typeof hospedeTitularSchema>;

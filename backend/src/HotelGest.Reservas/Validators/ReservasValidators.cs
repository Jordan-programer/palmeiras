using System.Text.RegularExpressions;
using FluentValidation;
using HotelGest.Reservas.Dtos;

namespace HotelGest.Reservas.Validators;

public static class ValidacaoRegras
{
    public static bool NomeCompletoValido(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return false;
        var partes = nome.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return partes.Length >= 2 && !nome.Any(char.IsDigit);
    }

    public static bool MaiorDeIdade(DateOnly? nasc)
    {
        if (!nasc.HasValue) return true;
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var idade = hoje.Year - nasc.Value.Year;
        if (hoje < nasc.Value.AddYears(idade)) idade--;
        return idade >= 18;
    }

    public static bool TelefoneValido(string? tel)
    {
        if (string.IsNullOrWhiteSpace(tel)) return false;
        var digits = Regex.Replace(tel, @"\D", "");
        return digits.Length >= 8;
    }
}

public sealed class ClienteCreateValidator : AbstractValidator<ClienteCreateDto>
{
    public ClienteCreateValidator()
    {
        RuleFor(x => x.nome)
            .Must(ValidacaoRegras.NomeCompletoValido)
            .WithMessage("Indique o nome completo (mínimo 2 palavras, sem números).");

        RuleFor(x => x.bi_passaporte)
            .NotEmpty().MinimumLength(4).MaximumLength(60)
            .WithMessage("Documento obrigatório (mínimo 4 caracteres).");

        RuleFor(x => x.nacionalidade)
            .NotEmpty().MinimumLength(2)
            .WithMessage("Nacionalidade obrigatória.");

        RuleFor(x => x.data_nascimento)
            .Must(ValidacaoRegras.MaiorDeIdade)
            .WithMessage("O hóspede titular deve ter 18 anos ou mais.");

        RuleFor(x => x.telefone)
            .Must(ValidacaoRegras.TelefoneValido)
            .WithMessage("Indique um telefone válido (mínimo 8 dígitos).");

        RuleFor(x => x.email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.email))
            .WithMessage("Indique um endereço de e-mail válido.");
    }
}

public sealed class ReservaCreateValidator : AbstractValidator<ReservaCreateDto>
{
    public ReservaCreateValidator()
    {
        RuleFor(x => x.id_cliente).GreaterThan(0);
        RuleFor(x => x.data_saida)
            .GreaterThan(x => x.data_entrada)
            .WithMessage("A data de saída deve ser posterior à data de entrada.");

        RuleFor(x => x.n_adultos).InclusiveBetween(1, 10);
        RuleFor(x => x.n_criancas).InclusiveBetween(0, 8);

        RuleFor(x => x)
            .Must(x => x.n_criancas == 0 || (x.criancas_idades != null && x.criancas_idades.Count == x.n_criancas))
            .WithMessage("Indique a idade de todas as crianças seleccionadas.");

        RuleForEach(x => x.criancas_idades)
            .InclusiveBetween(0, 17)
            .When(x => x.criancas_idades != null)
            .WithMessage("A idade de cada criança deve estar entre 0 e 17 anos.");

        RuleFor(x => x.pedidos_especiais)
            .MaximumLength(300)
            .WithMessage("Os pedidos especiais não podem exceder 300 caracteres.");

        RuleFor(x => x.voo_numero)
            .NotEmpty()
            .When(x => x.transfer_aeroporto)
            .WithMessage("Indique o número do voo para o transfer do aeroporto.");

        RuleFor(x => x.voo_hora_chegada)
            .NotNull()
            .When(x => x.transfer_aeroporto)
            .WithMessage("Indique a hora prevista de chegada do voo.");
    }
}

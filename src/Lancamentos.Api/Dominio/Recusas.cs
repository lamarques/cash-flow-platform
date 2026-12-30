using Plataforma.Web;

namespace Lancamentos.Api.Dominio;

public static class Recusas
{
    public static readonly Recusa ChaveAusente = new(400, "CHAVE_OPERACAO_AUSENTE",
        "Informe o cabeçalho Idempotency-Key, com 1 a 100 caracteres.");
    public static readonly Recusa TipoInvalido = new(400, "TIPO_INVALIDO", "O tipo deve ser CREDITO ou DEBITO.");
    public static readonly Recusa ValorInvalido = new(400, "VALOR_INVALIDO",
        "O valor é obrigatório, em número decimal, maior que zero e de até 999999999999.99.");
    public static readonly Recusa ValorComPrecisaoExcessiva = new(400, "VALOR_COM_PRECISAO_EXCESSIVA",
        "O valor deve ter no máximo duas casas decimais. Ele não é arredondado.");
    public static readonly Recusa DataInvalida = new(400, "PEDIDO_INVALIDO", "A data efetiva deve estar no formato AAAA-MM-DD.");
    public static readonly Recusa DataFutura = new(400, "DATA_FUTURA",
        "A data efetiva não pode ser posterior à data atual em America/Sao_Paulo.");
    public static readonly Recusa DescricaoInvalida = new(400, "PEDIDO_INVALIDO",
        "A descrição deve ter no máximo 500 caracteres, sem caractere nulo.");
    public static readonly Recusa PeriodoInvalido = new(400, "PERIODO_INVALIDO",
        "Informe inicio e fim no formato AAAA-MM-DD, com inicio até fim.");
    public static readonly Recusa PaginacaoInvalida = new(400, "PEDIDO_INVALIDO",
        "O limite vai de 1 a 200, e o cursor deve ser o devolvido pela página anterior.");
    public static readonly Recusa NaoEncontrado = new(404, "LANCAMENTO_NAO_ENCONTRADO", "Lançamento não encontrado.");
    public static readonly Recusa ConflitoDeOperacao = new(409, "CONFLITO_DE_OPERACAO",
        "Esta Idempotency-Key já identifica uma operação com outros dados. Nada foi registrado.");
    public static readonly Recusa JaEstornado = new(409, "LANCAMENTO_JA_ESTORNADO", "O lançamento já foi estornado.");
    public static readonly Recusa EstornoNaoPodeSerEstornado = new(409, "ESTORNO_NAO_PODE_SER_ESTORNADO",
        "Um estorno não pode ser estornado. Registre um novo lançamento.");
}

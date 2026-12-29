using Consolidado.Api.Aplicacao;

namespace Consolidado.Api.Api;

/// <summary>
/// Refaz a projeção a partir do razão. É um comando local, e não uma rota: quem pode usá-lo já tem acesso ao ambiente.
/// Ele só reinicia a projeção. Quem relê os movimentos é a consolidação contínua, que já está em execução.
/// </summary>
public static class ComandoReconstruir
{
    private const string AceitarPerda = "--aceitar-perda-da-origem";

    public static async Task<int> Executar(IProjecao projecao, string[] opcoes)
    {
        if (opcoes.Except([AceitarPerda]).Any())
        {
            Console.Error.WriteLine($"Uso: reconstruir [{AceitarPerda}]");
            return 2;
        }
        if (await projecao.Reconstruir(opcoes.Contains(AceitarPerda)) == ResultadoDaReconstrucao.Iniciada)
        {
            Console.WriteLine("Projeção reiniciada. O relatório responde 503 até a releitura do razão terminar.");
            return 0;
        }
        Console.Error.WriteLine($"""
            Recusado: o histórico de Lançamentos não é o mesmo que foi consolidado (HISTORICO_DIVERGENTE).
            Reconstruir refaz os totais, mas não recupera lançamentos perdidos. Os totais atuais podem ser a única
            evidência deles: guarde uma cópia do banco do Consolidado e recupere o banco de Lançamentos primeiro.
            Para seguir mesmo assim, repita com {AceitarPerda}.
            """);
        return 1;
    }
}

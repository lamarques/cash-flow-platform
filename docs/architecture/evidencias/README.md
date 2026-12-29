# Evidências dos experimentos preliminares

Status: experimentos de 28/12/2026, anteriores à implementação. Apoiaram decisões de arquitetura e não comprovam critérios de aceite. O que foi medido na solução está em [testes e resultados](../testes-e-resultados.md).

| Experimento | Pergunta | Apoia | Roteiro |
| --- | --- | --- | --- |
| E1 | A ordem de confirmação pode esconder um registro do leitor? | [ADR-0003](../adr/0003-sequencia-controlada.md) | `integridade.py` |
| E2 | Com 8 escritores, 2 consumidores e quedas simuladas, há perda ou repetição? O atraso é recuperado com a escrita em andamento? | ADR-0002, ADR-0003 | `integridade.py` |
| E3 | Página com lacuna é recusada? A reconstrução chega aos mesmos totais? | [ADR-0010](../adr/0010-bloqueio-diante-de-movimento-defeituoso.md) | `integridade.py` |
| E4 | Quanto a sequência controlada limita a vazão? | ADR-0003 | `desempenho.sh` |
| E5 | Guardar o acumulado, somar o razão ou somar os dias? | [ADR-0004](../adr/0004-totais-por-dia.md) | `desempenho.sh` |

## Como repetir

Precisa de Docker e Python 3. Use só um banco descartável: os roteiros apagam e recriam as tabelas.

~~~sh
docker run -d --name exp -e POSTGRES_PASSWORD=exp -p 5544:5432 postgres:18-alpine
python3 -m venv .venv && .venv/bin/pip install "psycopg[binary]"
.venv/bin/python integridade.py "host=localhost port=5544 user=postgres password=exp"
sh desempenho.sh exp
docker rm -f exp
~~~

A semente dos sorteios é fixa, mas a concorrência muda as contagens a cada execução. O que deve se repetir é o resultado de cada verificação.

## Resultado de 28/12/2026

Máquina: 4 núcleos (Xeon 2,1 GHz), 15 GB de memória, Linux, PostgreSQL 18.7 em contêiner. Saída integral em [resultado-integridade.txt](resultado-integridade.txt) e [resultado-desempenho.txt](resultado-desempenho.txt).

- **Integridade:** todas as verificações passaram.
- **Vazão:** com a sequência controlada, de 1.200 a 1.700 registros por segundo. Com a sequência comum, até 9.600. A carga de referência é de 10 por segundo.
- **Saldo:** ver a tabela de [DA-04](../drivers-e-alternativas.md#da-04-cálculo-do-saldo-acumulado).

## Uma execução que falhou

Na primeira execução de E2, os escritores não tinham limite de ritmo e chegaram a cerca de 900 registros por segundo. Com páginas de 200, uma pausa artificial de 20 ms e quedas frequentes, os consumidores não alcançaram os escritores enquanto a escrita durou. Não houve perda nem diferença nos totais.

O roteiro atual usa páginas de 500 e limita a escrita a cerca de 100 por segundo na fase de recuperação, dez vezes a carga de referência. A conclusão vale para a arquitetura: **a recuperação só termina se a consolidação for mais rápida que o registro**, e essa margem precisa ser medida.

## Limites

- Os dois serviços foram simulados no mesmo banco, sem HTTP, autenticação nem C#.
- As quedas foram simuladas por interrupção da conexão, e não pela morte do servidor de banco.
- As verificações foram refeitas com os serviços reais, em testes automatizados e ensaios.

## Verificação avulsa do Keycloak

Foi verificado, sem roteiro publicado, que o Keycloak 26.8 em contêiner importa os comerciantes de um arquivo, emite credencial de 900 segundos com `comerciante_id` e mantém o mesmo emissor visto de fora e de dentro da rede dos contêineres. Ele ficou pronto em 23 segundos e usou cerca de 830 MB de memória.

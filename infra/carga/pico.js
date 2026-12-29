// Pico do consolidado: RNF-002, RNF-003, RNF-008 e CA-007, com registros ao mesmo tempo.
//
// Três medidas que não se confundem:
//   perda      consulta oferecida que não foi atendida. Inclui a que o gerador não conseguiu iniciar.
//              Os registros oferecidos são contados do mesmo modo, com tolerância zero.
//   atraso     o saldo ainda é o anterior, que estava correto. Medido em segundos.
//              Toda medida iniciada aparece no resultado, também a que não terminou.
//   incorreção o saldo não é nem o anterior nem o novo. Nunca é tolerada.
import http from 'k6/http';
import { sleep } from 'k6';
import exec from 'k6/execution';
import { Counter, Gauge, Trend } from 'k6/metrics';
import {
  CONSOLIDADO, coerente, contagem, credencial, dia, estornar, iguais, lerSaldo, numero, registrar, totalAnotado,
} from './comum.js';

const TAXA = Number(__ENV.TAXA || 50);
const SEGUNDOS = Number(__ENV.SEGUNDOS || 300);
const REGISTROS = Number(__ENV.REGISTROS || 10);
// Consultas simultâneas que o gerador consegue manter. Poucas demais fazem consultas não serem iniciadas.
const VUS = Number(__ENV.VUS || TAXA * 4);
const VUS_DE_REGISTRO = Number(__ENV.VUS_DE_REGISTRO || 100);
const OFERECIDAS = TAXA * SEGUNDOS;
const REGISTROS_OFERECIDOS = REGISTROS * SEGUNDOS;
const PERDA_MAXIMA = 0.05;

// A sonda desiste de uma medida depois deste tempo e a declara não concluída.
const LIMITE_DA_MEDIDA = 30000;
// Dentro da meta, uma medida leva no máximo 5 s, mais até 1 s de pausa. Menos medidas que isto não sustentam a conclusão.
const MEDIDAS_MINIMAS = Math.max(1, Math.floor(SEGUNDOS / 6));

const iniciadas = new Counter('consultas_iniciadas');
const atendidas = new Counter('consultas_atendidas');
const timeout = new Counter('perda_timeout');
const recusa = new Counter('perda_recusa');
const erro = new Counter('perda_erro');
const incorretos = new Counter('saldos_incorretos');
const registrosIniciados = new Counter('registros_iniciados');
const registrosConfirmados = new Counter('registros_confirmados');
const registrosComFalha = new Counter('registros_com_falha');

const atraso = new Trend('atraso_ms');
const medidasIniciadas = new Counter('medidas_iniciadas');
const medidasConcluidas = new Counter('medidas_concluidas');
const medidasNaoConcluidas = new Counter('medidas_nao_concluidas');
// Vale 1 enquanto há medida aberta. Se terminar o teste em 1, a última medida foi interrompida.
const medidaAberta = new Gauge('medida_aberta');

export const options = {
  scenarios: {
    consulta: {
      executor: 'constant-arrival-rate', exec: 'consultar',
      rate: TAXA, timeUnit: '1s', duration: `${SEGUNDOS}s`, preAllocatedVUs: Math.min(TAXA, VUS), maxVUs: VUS,
    },
    registro: {
      executor: 'constant-arrival-rate', exec: 'escrever',
      rate: REGISTROS, timeUnit: '1s', duration: `${SEGUNDOS}s`, preAllocatedVUs: Math.min(10, VUS_DE_REGISTRO), maxVUs: VUS_DE_REGISTRO,
    },
    // A tolerância cobre a pior medida: escrita de 10 s, limite de 30 s e a última consulta. Nenhuma é cortada no fim.
    sonda: { executor: 'constant-vus', exec: 'medirAtraso', vus: 1, duration: `${SEGUNDOS}s`, gracefulStop: '50s' },
  },
  setupTimeout: '120s',
  summaryTrendStats: ['count', 'med', 'p(95)', 'p(99)', 'max'],
  thresholds: {
    // Contar as atendidas sobre as oferecidas pega também o que o gerador não iniciou.
    consultas_atendidas: [`count>=${Math.ceil(OFERECIDAS * (1 - PERDA_MAXIMA))}`],
    saldos_incorretos: ['count==0'],
    // Contar os confirmados sobre os oferecidos pega o registro que falhou, o interrompido e o não iniciado.
    registros_confirmados: [`count>=${REGISTROS_OFERECIDOS}`],
    atraso_ms: ['max<=5000'],
    // Sem estas três, um teste sem medidas, ou com a pior delas interrompida, pareceria aprovado.
    medidas_concluidas: [`count>=${MEDIDAS_MINIMAS}`],
    medidas_nao_concluidas: ['count==0'],
    medida_aberta: ['value==0'],
    'http_req_duration{scenario:consulta}': ['p(95)<=300'],
    'http_req_duration{scenario:registro}': ['p(95)<=500'],
  },
};

// ---------- Massa conhecida: dados que não mudam durante o teste, com o saldo exato de cada dia ----------
const DIAS = 120;
const diaDaMassa = (i) => new Date(Date.UTC(2026, 0, 1 + i)).toISOString().slice(0, 10);

function montarMassa() {
  const esperado = [];
  let anterior = 0;
  for (let i = 0; i < DIAS; i++) {
    const [creditos, debitos] = [10037 + i * 11, 5019 + i * 7];
    esperado.push({ anterior, creditos, debitos, resultado: creditos - debitos, acumulado: anterior + creditos - debitos });
    anterior += creditos - debitos;
  }
  return esperado;
}
const ESPERADO = montarMassa();

export function setup() {
  const leitura = credencial('carga-leitura');
  // Chaves fixas: repetir o teste reenvia as mesmas operações, e a massa continua igual.
  for (let i = 0; i < DIAS; i++) {
    const dataEfetiva = diaDaMassa(i);
    exigir(registrar(leitura, `massa-c-${i}`, { tipo: 'CREDITO', valor: ESPERADO[i].creditos / 100, dataEfetiva }));
    exigir(registrar(leitura, `massa-d-${i}`, { tipo: 'DEBITO', valor: ESPERADO[i].debitos / 100, dataEfetiva }));
    if (i % 4 === 0) {
      const errado = exigir(registrar(leitura, `massa-x-${i}`, { tipo: 'CREDITO', valor: 999.99, dataEfetiva }));
      exigir(estornar(leitura, `massa-e-${i}`, errado));
    }
  }
  for (let t = 0; ; t++) {
    const r = consultarSaldo(leitura, diaDaMassa(DIAS - 1));
    if (r.status === 200 && iguais(lerSaldo(r), ESPERADO[DIAS - 1])) break;
    if (t > 60) exec.test.abort('A massa não foi consolidada em 60 s.');
    sleep(1);
  }
  return { leitura, escrita: credencial('carga-escrita'), sonda: credencial('carga-sonda'), execucao: Date.now().toString(36) };
}

function exigir(lancamento) {
  if (!lancamento) exec.test.abort('Preparação falhou: a massa não foi confirmada.');
  return lancamento;
}

const consultarSaldo = (c, data) =>
  http.get(`${CONSOLIDADO}/v1/consolidados/${data}`, { headers: c.cabecalhos, timeout: '2s', tags: { name: 'GET consolidado' } });

// ---------- 50 consultas por segundo ----------
export function consultar(c) {
  iniciadas.add(1);
  // Uma em cada cinco lê o comerciante que está recebendo registros.
  const mutavel = exec.scenario.iterationInTest % 5 === 0;
  const i = Math.floor(Math.random() * DIAS);
  const r = mutavel ? consultarSaldo(c.escrita, dia()) : consultarSaldo(c.leitura, diaDaMassa(i));

  if (r.status === 200) {
    atendidas.add(1);
    const saldo = lerSaldo(r);
    if (mutavel ? !coerente(saldo) : !iguais(saldo, ESPERADO[i])) {
      incorretos.add(1);
      console.error(`Saldo incorreto: ${r.body}`);
    }
  } else if (r.status === 0) timeout.add(1);
  else if (r.status === 429 || r.status === 503) recusa.add(1);
  else erro.add(1);
}

// ---------- 10 registros por segundo ----------
export function escrever(c) {
  registrosIniciados.add(1);
  const n = exec.scenario.iterationInTest;
  const chave = `${c.execucao}-${n}`;
  const l = registrar(c.escrita, chave,
    { tipo: n % 3 ? 'CREDITO' : 'DEBITO', valor: 1.01, dataEfetiva: dia(-(n % 30)), descricao: `Carga ${chave}` });
  (l ? registrosConfirmados : registrosComFalha).add(1);
}

// ---------- Atraso: um comerciante só da sonda, com um registro por vez. Só há dois saldos corretos: antes e depois ----------
let ordem = 0;
let sondaParada = false;
const tempoEsgotado = () => Date.now() - exec.scenario.startTime >= SEGUNDOS * 1000;

export function medirAtraso(c) {
  // Depois de uma medida sem desfecho, o saldo de partida é desconhecido, e novas medidas não teriam valor.
  if (sondaParada) return sleep(1);
  const datas = { passado: dia(-10), hoje: dia() };
  const antes = {};
  for (const d of ['passado', 'hoje']) {
    while (!antes[d]) {
      if (tempoEsgotado()) return;
      antes[d] = saldoDaSonda(c, datas[d]);
      if (!antes[d]) sleep(0.1);
    }
  }

  // Registro atual, retroativo e estorno do retroativo, com espera entre eles.
  const atual = { passado: antes.passado, hoje: somar(antes.hoje, 0, 300) };
  if (!medir(c, 'atual', datas, antes, atual, (chave) =>
    registrar(c.sonda, chave, { tipo: 'CREDITO', valor: 3, dataEfetiva: datas.hoje }))) return;
  const comDebito = { passado: somarDebito(atual.passado, 200), hoje: somar(atual.hoje, -200, 0) };
  const retroativo = medir(c, 'retroativo', datas, atual, comDebito, (chave) =>
    registrar(c.sonda, chave, { tipo: 'DEBITO', valor: 2, dataEfetiva: datas.passado }));
  if (retroativo) medir(c, 'estorno', datas, comDebito, atual, (chave) => estornar(c.sonda, chave, retroativo));
}

const somar = (s, anterior, creditos) => ({
  anterior: s.anterior + anterior, creditos: s.creditos + creditos, debitos: s.debitos,
  resultado: s.resultado + creditos, acumulado: s.acumulado + anterior + creditos,
});
const somarDebito = (s, v) => Object.assign({}, s, { debitos: s.debitos + v, resultado: s.resultado - v, acumulado: s.acumulado - v });

/** O saldo do dia, ou null se a consulta não foi atendida. */
function saldoDaSonda(c, data) {
  const r = consultarSaldo(c.sonda, data);
  return r.status === 200 ? lerSaldo(r) : null;
}

/** Mede uma operação. Devolve o lançamento, ou null se não houver o que medir em seguida. */
function medir(c, tipo, datas, antes, depois, operacao) {
  if (tempoEsgotado()) return null;
  medidasIniciadas.add(1);
  medidaAberta.add(1);
  const l = operacao(`${c.execucao}-sonda-${ordem}`);
  const confirmado = Date.now();
  const desfecho = l ? acompanhar(c, datas, antes, depois, confirmado) : 'SEM_CONFIRMACAO';
  const ms = Date.now() - confirmado;
  if (desfecho === 'CONCLUIDA') {
    medidasConcluidas.add(1);
    atraso.add(ms);
  } else {
    medidasNaoConcluidas.add(1);
    sondaParada = true;
    console.error(`Medida ${ordem} (${tipo}) sem conclusão: ${desfecho}, depois de ${ms} ms. A sonda parou.`);
  }
  console.log(['MEDIDA', ordem++, tipo, new Date(confirmado).toISOString(), ms, desfecho].join(','));
  medidaAberta.add(0);
  if (desfecho !== 'CONCLUIDA') return null;
  sleep(Math.random()); // evita medir sempre no mesmo ponto do intervalo de busca
  return l;
}

/** Consulta o dia do lançamento e o dia de hoje, o primeiro e o último dos afetados, até os dois mostrarem o efeito. */
function acompanhar(c, datas, antes, depois, confirmado) {
  const faltam = new Set(['passado', 'hoje']);
  while (Date.now() - confirmado < LIMITE_DA_MEDIDA) {
    for (const d of [...faltam]) {
      const saldo = saldoDaSonda(c, datas[d]);
      if (!saldo) continue; // consulta não atendida: o efeito ainda não foi visto, e o tempo segue contando
      if (iguais(saldo, depois[d])) faltam.delete(d);
      else if (!iguais(saldo, antes[d])) {
        incorretos.add(1);
        console.error(`Saldo incorreto na sonda (${d}): ${JSON.stringify({ saldo, antes: antes[d], depois: depois[d] })}`);
        return 'SALDO_INCORRETO';
      }
    }
    if (faltam.size === 0) return 'CONCLUIDA';
    sleep(0.05);
  }
  return 'LIMITE_ESGOTADO';
}

// ---------- Resultado ----------
export function handleSummary(dados) {
  const total = (nome) => contagem(dados, nome);
  const valores = (nome) => (dados.metrics[nome] ? dados.metrics[nome].values : {});
  const naoIniciadas = Math.max(0, OFERECIDAS - total('consultas_iniciadas'));
  // Se o gerador iniciar uma a mais no limite do tempo, ela também entra na conta.
  const oferecidas = Math.max(OFERECIDAS, total('consultas_iniciadas'));
  const perdas = oferecidas - total('consultas_atendidas');
  const consulta = valores('http_req_duration{scenario:consulta}');
  const registro = valores('http_req_duration{scenario:registro}');
  const a = valores('atraso_ms');
  const registros = Math.max(REGISTROS_OFERECIDOS, total('registros_iniciados'));
  const interrompidos = total('registros_iniciados') - total('registros_confirmados') - total('registros_com_falha');
  const interrompidas = total('medidas_iniciadas') - total('medidas_concluidas') - total('medidas_nao_concluidas');
  const metas = Object.entries(dados.metrics).flatMap(([nome, m]) =>
    Object.entries(m.thresholds || {}).map(([regra, r]) => `  [${r.ok ? 'atingida' : 'NÃO ATINGIDA'}] ${nome}: ${regra}`));
  return Object.assign(totalAnotado(dados), {
    stdout: `
Pico: ${TAXA} consultas/s e ${REGISTROS} registros/s por ${SEGUNDOS} s, em ${new Date().toISOString()}

Consultas oferecidas   ${oferecidas}
  atendidas            ${total('consultas_atendidas')}
  perdidas             ${perdas} (${numero((100 * perdas) / oferecidas, 3)}%)
    não iniciadas      ${naoIniciadas}
    tempo esgotado     ${total('perda_timeout')} (espera de 2 s)
    recusadas          ${total('perda_recusa')}
    com erro           ${total('perda_erro')}
Saldos incorretos      ${total('saldos_incorretos')}

Registros oferecidos   ${registros}
  confirmados          ${total('registros_confirmados')}
  não iniciados        ${registros - total('registros_iniciados')}
  com falha            ${total('registros_com_falha')}
  interrompidos        ${interrompidos}

Medidas de atraso      ${total('medidas_iniciadas')}
  concluídas           ${total('medidas_concluidas')}: mediana ${numero(a.med)} ms, p95 ${numero(a['p(95)'])} ms, maior ${numero(a.max)} ms
  não concluídas       ${total('medidas_nao_concluidas')} (sem confirmação, saldo incorreto ou mais de ${LIMITE_DA_MEDIDA / 1000} s)
  interrompidas        ${interrompidas}

Tempo de consulta      p95 ${numero(consulta['p(95)'], 1)} ms, p99 ${numero(consulta['p(99)'], 1)} ms, maior ${numero(consulta.max, 1)} ms
Tempo de registro      p95 ${numero(registro['p(95)'], 1)} ms, p99 ${numero(registro['p(99)'], 1)} ms, maior ${numero(registro.max, 1)} ms

Metas:
${metas.join('\n')}
`,
  });
}

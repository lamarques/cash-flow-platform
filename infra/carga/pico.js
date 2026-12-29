// Pico do consolidado: RNF-002, RNF-003, RNF-008 e CA-007, com registros ao mesmo tempo.
//
// Três medidas que não se confundem:
//   perda      consulta oferecida que não foi atendida. Inclui a que o gerador não conseguiu iniciar.
//   atraso     o saldo ainda é o anterior, que estava correto. Medido em segundos.
//   incorreção o saldo não é nem o anterior nem o novo. Nunca é tolerada.
import http from 'k6/http';
import { sleep } from 'k6';
import exec from 'k6/execution';
import { Counter, Trend } from 'k6/metrics';
import { CONSOLIDADO, coerente, credencial, dia, estornar, iguais, lerSaldo, numero, registrar } from './comum.js';

const TAXA = Number(__ENV.TAXA || 50);
const SEGUNDOS = Number(__ENV.SEGUNDOS || 300);
const REGISTROS = Number(__ENV.REGISTROS || 10);
// Consultas simultâneas que o gerador consegue manter. Poucas demais fazem consultas não serem iniciadas.
const VUS = Number(__ENV.VUS || TAXA * 4);
const OFERECIDAS = TAXA * SEGUNDOS;
const PERDA_MAXIMA = 0.05;

const iniciadas = new Counter('consultas_iniciadas');
const atendidas = new Counter('consultas_atendidas');
const timeout = new Counter('perda_timeout');
const recusa = new Counter('perda_recusa');
const erro = new Counter('perda_erro');
const incorretos = new Counter('saldos_incorretos');
const atraso = new Trend('atraso_ms');
const falhasDeRegistro = new Counter('registros_com_falha');

export const options = {
  scenarios: {
    consulta: {
      executor: 'constant-arrival-rate', exec: 'consultar',
      rate: TAXA, timeUnit: '1s', duration: `${SEGUNDOS}s`, preAllocatedVUs: Math.min(TAXA, VUS), maxVUs: VUS,
    },
    registro: {
      executor: 'constant-arrival-rate', exec: 'escrever',
      rate: REGISTROS, timeUnit: '1s', duration: `${SEGUNDOS}s`, preAllocatedVUs: 10, maxVUs: 100,
    },
    sonda: { executor: 'constant-vus', exec: 'medirAtraso', vus: 1, duration: `${SEGUNDOS}s`, gracefulStop: '40s' },
  },
  setupTimeout: '120s',
  summaryTrendStats: ['count', 'med', 'p(95)', 'p(99)', 'max'],
  thresholds: {
    // Contar as atendidas sobre as oferecidas pega também o que o gerador não iniciou.
    consultas_atendidas: [`count>=${Math.ceil(OFERECIDAS * (1 - PERDA_MAXIMA))}`],
    saldos_incorretos: ['count==0'],
    atraso_ms: ['max<=5000'],
    registros_com_falha: ['count==0'],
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
      exigir(estornar(leitura, `massa-e-${i}`, errado.json('id')));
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

function exigir(r) {
  if (r.status !== 201) exec.test.abort(`Preparação falhou: ${r.status} ${r.body}`);
  return r;
}

const consultarSaldo = (cabecalhos, data) =>
  http.get(`${CONSOLIDADO}/v1/consolidados/${data}`, { headers: cabecalhos, timeout: '2s', tags: { name: 'GET consolidado' } });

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
  const r = registrar(c.escrita, `${c.execucao}-${exec.scenario.iterationInTest}`,
    { tipo: exec.scenario.iterationInTest % 3 ? 'CREDITO' : 'DEBITO', valor: 1.01, dataEfetiva: dia(-(exec.scenario.iterationInTest % 30)) });
  if (r.status !== 201) falhasDeRegistro.add(1);
}

// ---------- Atraso: um comerciante só da sonda, com um registro por vez. Só há dois saldos corretos: antes e depois ----------
export function medirAtraso(c) {
  const passado = dia(-10);
  const hoje = dia();
  const antes = { passado: saldoDaSonda(c, passado), hoje: saldoDaSonda(c, hoje) };

  // Registro atual, retroativo e estorno do retroativo, com espera entre eles.
  const atual = medir(c, antes, (n) => registrar(c.sonda, n, { tipo: 'CREDITO', valor: 3 }),
    { passado: antes.passado, hoje: somar(antes.hoje, 0, 300) });
  const retroativo = medir(c, atual.saldos, (n) => registrar(c.sonda, n, { tipo: 'DEBITO', valor: 2, dataEfetiva: passado }),
    { passado: somarDebito(atual.saldos.passado, 200), hoje: somar(atual.saldos.hoje, -200, 0) });
  medir(c, retroativo.saldos, (n) => estornar(c.sonda, n, retroativo.id), atual.saldos);
}

const somar = (s, anterior, creditos) => ({
  anterior: s.anterior + anterior, creditos: s.creditos + creditos, debitos: s.debitos,
  resultado: s.resultado + creditos, acumulado: s.acumulado + anterior + creditos,
});
const somarDebito = (s, v) => Object.assign({}, s, { debitos: s.debitos + v, resultado: s.resultado - v, acumulado: s.acumulado - v });

function saldoDaSonda(c, data) {
  for (;;) {
    const r = consultarSaldo(c.sonda, data);
    if (r.status === 200) return lerSaldo(r);
    sleep(0.1);
  }
}

function medir(c, antes, operacao, depois) {
  const r = operacao(`${c.execucao}-sonda-${exec.scenario.iterationInTest}-${Math.random()}`);
  if (r.status !== 201) { falhasDeRegistro.add(1); return { saldos: antes, id: null }; }
  const confirmado = Date.now();
  // O dia do lançamento e o dia de hoje: o primeiro e o último dos dias afetados.
  const faltam = new Set(['passado', 'hoje']);
  while (faltam.size > 0 && Date.now() - confirmado < 30000) {
    for (const d of [...faltam]) {
      const saldo = saldoDaSonda(c, d === 'hoje' ? dia() : dia(-10));
      if (iguais(saldo, depois[d])) faltam.delete(d);
      else if (!iguais(saldo, antes[d])) {
        incorretos.add(1);
        console.error(`Saldo incorreto na sonda (${d}): ${JSON.stringify({ saldo, antes: antes[d], depois: depois[d] })}`);
        faltam.delete(d);
      }
    }
    if (faltam.size > 0) sleep(0.05);
  }
  atraso.add(Date.now() - confirmado);
  sleep(Math.random()); // evita medir sempre no mesmo ponto do intervalo de busca
  return { saldos: depois, id: r.json('id') };
}

// ---------- Resultado ----------
export function handleSummary(dados) {
  const total = (nome) => (dados.metrics[nome] ? dados.metrics[nome].values.count : 0);
  const valores = (nome) => (dados.metrics[nome] ? dados.metrics[nome].values : {});
  const naoIniciadas = Math.max(0, OFERECIDAS - total('consultas_iniciadas'));
  // Se o gerador iniciar uma a mais no limite do tempo, ela também entra na conta.
  const oferecidas = Math.max(OFERECIDAS, total('consultas_iniciadas'));
  const perdas = oferecidas - total('consultas_atendidas');
  const consulta = valores('http_req_duration{scenario:consulta}');
  const registro = valores('http_req_duration{scenario:registro}');
  const a = valores('atraso_ms');
  const metas = Object.entries(dados.metrics).flatMap(([nome, m]) =>
    Object.entries(m.thresholds || {}).map(([regra, r]) => `  [${r.ok ? 'atingida' : 'NÃO ATINGIDA'}] ${nome}: ${regra}`));
  return {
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
Atraso de consolidação mediana ${numero(a.med)} ms, maior ${numero(a.max)} ms, em ${a.count || 0} medidas
Tempo de consulta      p95 ${numero(consulta['p(95)'], 1)} ms, p99 ${numero(consulta['p(99)'], 1)} ms, maior ${numero(consulta.max, 1)} ms
Tempo de registro      p95 ${numero(registro['p(95)'], 1)} ms, p99 ${numero(registro['p(99)'], 1)} ms, maior ${numero(registro.max, 1)} ms
Registros com falha    ${total('registros_com_falha')}

Metas:
${metas.join('\n')}
`,
  };
}

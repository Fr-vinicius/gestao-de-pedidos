// O único lugar que transforma número e data em texto: sempre pt-BR, no fuso do navegador.

const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const inteiro = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 0 });
// Até seis casas: um valor com casas demais aparece como foi digitado, para o erro fazer sentido.
const decimal = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 6,
});
const dataEHora = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: '2-digit',
  year: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
});
const dataEHoraComSegundos = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: '2-digit',
  year: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
});

const MINUTO_MS = 60_000;
const HORA_MS = 60 * MINUTO_MS;

function comSinalDeMenos(texto: string): string {
  return texto.replace('-', '−');
}

export function formatarMoeda(valor: number): string {
  return comSinalDeMenos(moeda.format(valor));
}

/** Inteiro com separador de milhar: "4.870". */
export function formatarNumero(valor: number): string {
  return comSinalDeMenos(inteiro.format(valor));
}

/** Valor sem o símbolo da moeda, como no campo de dinheiro: "1.234,56". */
export function formatarDecimal(valor: number): string {
  return comSinalDeMenos(decimal.format(valor));
}

// O Intl separa a data da hora com ", "; o produto usa um espaço só: "17/12/26 14:32".
function semVirgula(texto: string): string {
  return texto.replace(', ', ' ');
}

/** "17/12/26 14:32" */
export function formatarData(data: Date): string {
  return semVirgula(dataEHora.format(data));
}

/** "17/12/26 14:32:05", para transições que acontecem com segundos de diferença. */
export function formatarDataComSegundos(data: Date): string {
  return semVirgula(dataEHoraComSegundos.format(data));
}

function mesmoDia(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() &&
    a.getMonth() === b.getMonth() &&
    a.getDate() === b.getDate()
  );
}

/** Relativa quando é de hoje ("agora", "há 3 min", "há 2 h"); nos outros dias, "17/12/26 14:32". */
export function formatarDataRelativa(data: Date, agora: Date): string {
  const passou = agora.getTime() - data.getTime();
  if (!mesmoDia(data, agora) || passou < 0) {
    return formatarData(data);
  }
  if (passou < MINUTO_MS) {
    return 'agora';
  }
  if (passou < HORA_MS) {
    return `há ${Math.floor(passou / MINUTO_MS)} min`;
  }
  return `há ${Math.floor(passou / HORA_MS)} h`;
}

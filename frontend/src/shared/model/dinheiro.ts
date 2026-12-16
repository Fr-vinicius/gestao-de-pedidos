// Máscara do campo de dinheiro: o que se digita são centavos ("24990" vira 249,90), e o que se cola
// é lido como número escrito, em pt-BR ou com ponto decimal.

/** O maior valor do banco, numeric(12,2), tem 12 dígitos contando os centavos. */
const DIGITOS_MAXIMOS = 12;

/** O valor a partir do que foi digitado, lido como centavos. Nulo quando não há dígito; undefined quando passa do limite. */
export function valorDosDigitos(texto: string): number | null | undefined {
  const digitos = texto.replace(/\D/g, '');
  if (digitos === '') {
    return null;
  }
  if (digitos.replace(/^0+/, '').length > DIGITOS_MAXIMOS) {
    return undefined;
  }
  return Number(digitos) / 100;
}

const PT_BR = [/^\d{1,3}(\.\d{3})+(,\d+)?$/, /^\d+(,\d+)?$/];
const COM_PONTO_DECIMAL = [/^\d{1,3}(,\d{3})+(\.\d+)?$/, /^\d+\.\d+$/];

/**
 * O valor de um texto colado: "1.234,56", "1234,56", "1234.56" e "R$ 1.234,56". Casas demais
 * passam como estão, para a validação recusar sem arredondar. Nulo quando o texto não é um valor.
 */
export function interpretarDinheiro(texto: string): number | null {
  const limpo = texto.replace(/R\$|\s/g, '');
  const negativo = /^[-−]/.test(limpo);
  const corpo = limpo.replace(/^[-−]/, '');
  let numero: number;
  if (PT_BR.some((formato) => formato.test(corpo))) {
    numero = Number(corpo.replace(/\./g, '').replace(',', '.'));
  } else if (COM_PONTO_DECIMAL.some((formato) => formato.test(corpo))) {
    numero = Number(corpo.replace(/,/g, ''));
  } else {
    return null;
  }
  return negativo ? -numero : numero;
}

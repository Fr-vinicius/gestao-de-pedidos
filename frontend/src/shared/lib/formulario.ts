import type { FieldValues, Path, UseFormSetError } from 'react-hook-form';

import { ErroDaApi } from '@/shared/model/erroDaApi';

/**
 * Coloca embaixo de cada campo o erro que a API devolveu para ele. Devolve se algum campo recebeu
 * erro: quando nenhum recebe, o erro é geral e vai para o alerta do formulário.
 */
export function aplicarErrosNosCampos<T extends FieldValues>(
  erro: unknown,
  definirErro: UseFormSetError<T>,
  campos: readonly Path<T>[],
): boolean {
  if (!(erro instanceof ErroDaApi)) {
    return false;
  }
  let aplicou = false;
  for (const campo of campos) {
    const mensagem = erro.erros[campo]?.[0];
    if (mensagem) {
      definirErro(campo, { type: 'api', message: mensagem }, { shouldFocus: !aplicou });
      aplicou = true;
    }
  }
  return aplicou;
}

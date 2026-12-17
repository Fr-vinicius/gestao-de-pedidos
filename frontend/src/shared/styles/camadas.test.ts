import { describe, expect, it } from 'vitest';

import combobox from '@/shared/ui/Combobox/Combobox.module.css?raw';
import confirmacao from '@/shared/ui/ConfirmDialog/ConfirmDialog.module.css?raw';
import painel from '@/shared/ui/DetailPanel/DetailPanel.module.css?raw';
import modal from '@/shared/ui/Modal/Modal.module.css?raw';
import toast from '@/shared/ui/Toast/Toast.module.css?raw';

import tokens from './tokens.css?raw';

const ORDEM = ['fixa', 'flutuante', 'painel', 'modal', 'confirmacao', 'assistente', 'toast'];

function camada(nome: string): number {
  const achado = new RegExp(`--camada-${nome}:\\s*(\\d+)`).exec(tokens);
  return Number(achado?.[1]);
}

describe('camadas', () => {
  it('sobem na ordem: conteúdo, painel lateral, modal, confirmação, assistente e toast por cima', () => {
    const valores = ORDEM.map(camada);

    expect(valores.every(Number.isFinite)).toBe(true);
    valores.slice(1).forEach((valor, indice) => expect(valor).toBeGreaterThan(valores[indice]!));
  });

  it('cada superfície usa o token da própria camada, sem número solto', () => {
    expect(combobox).toMatch(/z-index:\s*var\(--camada-flutuante\)/);
    expect(painel).toMatch(/z-index:\s*var\(--camada-painel\)/);
    expect(modal).toMatch(/z-index:\s*var\(--camada-modal\)/);
    expect(confirmacao).toMatch(/z-index:\s*var\(--camada-confirmacao\)/);
    expect(toast).toMatch(/z-index:\s*var\(--camada-toast\)/);
  });

  it('a fila de avisos fica acima do botão do assistente, para ele não cobrir um aviso', () => {
    expect(toast).toMatch(
      /bottom:\s*calc\(var\(--assistente-base\) \+ var\(--assistente-botao\) \+ var\(--space-\d+\)\)/,
    );
    expect(tokens).toMatch(/--assistente-botao:\s*56px/);
  });
});

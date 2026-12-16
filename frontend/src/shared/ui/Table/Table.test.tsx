import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { Linha, Table, Td, Th } from './Table';

function Tabela({
  direcao = null,
  aoOrdenar = () => {},
  aoClicar,
  atualizando,
  destacada,
}: {
  direcao?: 'asc' | 'desc' | null;
  aoOrdenar?: () => void;
  aoClicar?: () => void;
  atualizando?: boolean;
  destacada?: boolean;
}) {
  return (
    <Table rotulo="Pedidos" atualizando={atualizando}>
      <thead>
        <tr>
          <Th>Pedido</Th>
          <Th alinhamento="direita" ordenacao={{ direcao, aoOrdenar }}>
            Valor
          </Th>
          <Th ocultarNoCelular>Data</Th>
        </tr>
      </thead>
      <tbody>
        <Linha aoClicar={aoClicar} selecionada destacada={destacada}>
          <Td>#A1B2C3</Td>
          <Td alinhamento="direita">R$ 249,90</Td>
          <Td ocultarNoCelular>há 3 min</Td>
        </Linha>
      </tbody>
    </Table>
  );
}

describe('Table', () => {
  it('é uma tabela dentro de uma região rolável com nome e foco pelo teclado', () => {
    render(<Tabela />);
    const regiao = screen.getByRole('region', { name: 'Pedidos' });

    expect(within(regiao).getByRole('table')).toBeInTheDocument();
    expect(regiao).toHaveAttribute('tabindex', '0');
    expect(screen.getAllByRole('columnheader')).toHaveLength(3);
  });

  it('coluna ordenável tem botão e aria-sort com a direção', async () => {
    const aoOrdenar = vi.fn();
    const { rerender } = render(<Tabela aoOrdenar={aoOrdenar} />);
    const cabecalho = screen.getByRole('columnheader', { name: 'Valor' });

    expect(cabecalho).toHaveAttribute('aria-sort', 'none');
    await userEvent.click(within(cabecalho).getByRole('button', { name: 'Valor' }));
    expect(aoOrdenar).toHaveBeenCalledOnce();

    rerender(<Tabela direcao="desc" />);
    expect(cabecalho).toHaveAttribute('aria-sort', 'descending');
    rerender(<Tabela direcao="asc" />);
    expect(cabecalho).toHaveAttribute('aria-sort', 'ascending');
    expect(screen.getByRole('columnheader', { name: 'Pedido' })).not.toHaveAttribute('aria-sort');
  });

  it('a linha inteira responde ao clique e marca a selecionada', async () => {
    const aoClicar = vi.fn();
    render(<Tabela aoClicar={aoClicar} />);
    const linha = screen.getAllByRole('row')[1] as HTMLElement;

    await userEvent.click(within(linha).getByText('há 3 min'));

    expect(aoClicar).toHaveBeenCalledOnce();
    expect(linha).toHaveAttribute('data-selecionada', 'true');
  });

  it('a linha destacada leva a marca do destaque, e as outras não', () => {
    const { rerender } = render(<Tabela />);
    const linha = () => screen.getAllByRole('row')[1] as HTMLElement;
    expect(linha()).not.toHaveAttribute('data-destacada');

    rerender(<Tabela destacada />);

    expect(linha()).toHaveAttribute('data-destacada', 'true');
  });

  it('atualizando, a tabela fica marcada como ocupada', () => {
    render(<Tabela atualizando />);

    expect(screen.getByRole('table')).toHaveAttribute('aria-busy', 'true');
  });
});

import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';

import { Combobox, type OpcaoDoCombobox, type SituacaoDaBusca } from './Combobox';

const CLIENTES: OpcaoDoCombobox[] = [
  { id: 'c1', rotulo: 'Maria Souza', detalhe: 'maria@exemplo.com' },
  { id: 'c2', rotulo: 'Maria Souza', detalhe: 'Sem e-mail' },
  { id: 'c3', rotulo: 'Mariana Lima', lateral: 'R$ 10,00' },
];

interface TesteProps {
  opcoes?: OpcaoDoCombobox[];
  aoEscolher?: (opcao: OpcaoDoCombobox) => void;
  situacao?: SituacaoDaBusca;
  erro?: string;
  semResultado?: string;
}

function Teste({
  opcoes = CLIENTES,
  aoEscolher = () => {},
  situacao,
  erro,
  semResultado,
}: TesteProps) {
  const [texto, setTexto] = useState('');
  const [aberto, setAberto] = useState(false);
  const [escolhida, setEscolhida] = useState<string | null>(null);
  return (
    <>
      <Combobox
        rotulo="Cliente"
        obrigatorio
        ajuda="A lista mostra os clientes desta conta."
        erro={erro}
        texto={texto}
        aoMudarTexto={setTexto}
        aberto={aberto}
        aoMudarAberto={setAberto}
        opcoes={opcoes}
        escolhida={escolhida}
        aoEscolher={(opcao) => {
          setEscolhida(opcao.id);
          setTexto(opcao.rotulo);
          aoEscolher(opcao);
        }}
        situacao={situacao}
        semResultado={semResultado}
      />
      <button type="button">Depois</button>
    </>
  );
}

describe('Combobox', () => {
  it('é um combobox com nome, obrigatório e ajuda ligada ao campo', () => {
    render(<Teste />);
    const campo = screen.getByRole('combobox', { name: 'Cliente' });

    expect(campo).toHaveAttribute('aria-required', 'true');
    expect(campo).toHaveAttribute('aria-expanded', 'false');
    expect(campo).toHaveAccessibleDescription('A lista mostra os clientes desta conta.');
  });

  it('abre pelo clique e mostra as opções com a segunda linha que diferencia', async () => {
    render(<Teste />);

    await userEvent.click(screen.getByRole('combobox'));

    expect(screen.getByRole('combobox')).toHaveAttribute('aria-expanded', 'true');
    const opcoes = screen.getAllByRole('option');
    expect(opcoes).toHaveLength(3);
    expect(opcoes[0]).toHaveTextContent('Maria Souzamaria@exemplo.com');
    expect(opcoes[1]).toHaveTextContent('Maria SouzaSem e-mail');
    expect(opcoes[2]).toHaveTextContent('Mariana LimaR$ 10,00');
  });

  it('setas andam pela lista, Enter escolhe e fecha', async () => {
    const aoEscolher = vi.fn();
    render(<Teste aoEscolher={aoEscolher} />);
    const campo = screen.getByRole('combobox');
    campo.focus();

    await userEvent.keyboard('{ArrowDown}');
    expect(campo).toHaveAttribute('aria-activedescendant', screen.getAllByRole('option')[0]?.id);
    await userEvent.keyboard('{ArrowDown}{ArrowDown}{ArrowDown}');
    expect(campo).toHaveAttribute('aria-activedescendant', screen.getAllByRole('option')[0]?.id);
    await userEvent.keyboard('{ArrowUp}{Enter}');

    expect(aoEscolher).toHaveBeenCalledExactlyOnceWith(CLIENTES[2]);
    expect(campo).toHaveValue('Mariana Lima');
    expect(campo).toHaveAttribute('aria-expanded', 'false');
  });

  it('Esc fecha sem escolher', async () => {
    const aoEscolher = vi.fn();
    render(<Teste aoEscolher={aoEscolher} />);
    screen.getByRole('combobox').focus();

    await userEvent.keyboard('{ArrowDown}{Escape}');

    expect(screen.getByRole('combobox')).toHaveAttribute('aria-expanded', 'false');
    expect(aoEscolher).not.toHaveBeenCalled();
  });

  it('o clique escolhe a opção e marca a escolhida', async () => {
    render(<Teste />);
    await userEvent.click(screen.getByRole('combobox'));

    await userEvent.click(screen.getAllByRole('option')[1] as HTMLElement);
    await userEvent.click(screen.getByRole('combobox'));

    expect(screen.getAllByRole('option')[1]).toHaveAttribute('aria-selected', 'true');
    expect(screen.getAllByRole('option')[0]).toHaveAttribute('aria-selected', 'false');
  });

  it('digitar abre a lista; sem opção, Enter não escolhe nada e o texto fica no campo', async () => {
    const aoEscolher = vi.fn();
    render(
      <Teste
        opcoes={[]}
        aoEscolher={aoEscolher}
        semResultado="Cliente novo. Cadastro feito ao criar o pedido."
      />,
    );

    await userEvent.type(screen.getByRole('combobox'), 'Ana');
    expect(screen.getByRole('combobox')).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('status')).toHaveTextContent(
      'Cliente novo. Cadastro feito ao criar o pedido.',
    );
    await userEvent.keyboard('{ArrowDown}{Enter}');

    expect(aoEscolher).not.toHaveBeenCalled();
    expect(screen.queryByRole('option')).not.toBeInTheDocument();
    expect(screen.getByRole('combobox')).toHaveValue('Ana');
  });

  it('mostra buscando, sem resultado e erro da busca', async () => {
    const { rerender } = render(<Teste opcoes={[]} situacao={{ tipo: 'buscando' }} />);
    await userEvent.click(screen.getByRole('combobox'));
    expect(screen.getByRole('status')).toHaveTextContent('Buscando…');

    rerender(<Teste opcoes={[]} />);
    expect(screen.getByRole('status')).toHaveTextContent('Nenhum resultado.');

    rerender(
      <Teste opcoes={[]} situacao={{ tipo: 'erro', mensagem: 'Sem conexão com o servidor.' }} />,
    );
    expect(screen.getByRole('alert')).toHaveTextContent('Sem conexão com o servidor.');
  });

  it('sair do campo fecha a lista', async () => {
    render(<Teste />);
    await userEvent.click(screen.getByRole('combobox'));

    await userEvent.tab();

    expect(screen.getByRole('combobox')).toHaveAttribute('aria-expanded', 'false');
    expect(screen.getByRole('button', { name: 'Depois' })).toHaveFocus();
  });

  it('o erro fica ligado ao campo e o marca como inválido', () => {
    render(<Teste erro="Campo obrigatório." />);
    const campo = screen.getByRole('combobox');

    expect(campo).toHaveAttribute('aria-invalid', 'true');
    expect(campo).toHaveAccessibleDescription(
      'A lista mostra os clientes desta conta. Campo obrigatório.',
    );
  });
});

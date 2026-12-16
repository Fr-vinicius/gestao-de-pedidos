import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { ListaPaginada } from './ListaPaginada';

const TABELA = <table aria-label="Clientes" />;

describe('ListaPaginada', () => {
  it('com a lista, mostra a contagem, a tabela e a paginação', async () => {
    const aoMudar = vi.fn();
    render(
      <ListaPaginada
        rotulo="Lista de clientes"
        contagem="45 clientes"
        atualizando={false}
        erro={null}
        vazio={null}
        paginacao={{ pagina: 1, tamanho: 20, total: 45, aoMudar }}
      >
        {TABELA}
      </ListaPaginada>,
    );

    expect(screen.getByRole('region', { name: 'Lista de clientes' })).toBeInTheDocument();
    expect(screen.getByText('45 clientes')).toBeInTheDocument();
    expect(screen.getByRole('table', { name: 'Clientes' })).toBeInTheDocument();
    expect(screen.queryByText('Atualizando…')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Ir para a próxima página' }));
    expect(aoMudar).toHaveBeenCalledWith(2);
  });

  it('na primeira carga, sem paginação; atualizando, avisa junto da contagem', () => {
    const { rerender } = render(
      <ListaPaginada
        rotulo="Lista de clientes"
        contagem="Carregando clientes…"
        atualizando={false}
        erro={null}
        vazio={null}
        paginacao={null}
      >
        {TABELA}
      </ListaPaginada>,
    );
    expect(screen.getByText('Carregando clientes…')).toBeInTheDocument();
    expect(screen.queryByRole('navigation', { name: 'Paginação' })).not.toBeInTheDocument();

    rerender(
      <ListaPaginada
        rotulo="Lista de clientes"
        contagem="45 clientes"
        atualizando
        erro={null}
        vazio={null}
        paginacao={null}
      >
        {TABELA}
      </ListaPaginada>,
    );
    expect(screen.getByText('Atualizando…')).toBeInTheDocument();
  });

  it('vazio toma o lugar da tabela', () => {
    render(
      <ListaPaginada
        rotulo="Lista de clientes"
        contagem="0 clientes"
        atualizando={false}
        erro={null}
        vazio={<p>Nenhum cliente ainda.</p>}
        paginacao={null}
      >
        {TABELA}
      </ListaPaginada>,
    );

    expect(screen.getByText('Nenhum cliente ainda.')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('o erro toma o lugar da lista, com tentar novamente', async () => {
    const aoTentarDeNovo = vi.fn();
    render(
      <ListaPaginada
        rotulo="Lista de clientes"
        contagem="Carregando clientes…"
        atualizando={false}
        erro={{
          mensagem: 'Não foi possível carregar os clientes.',
          aoTentarDeNovo,
          tentando: false,
        }}
        vazio={null}
        paginacao={null}
      >
        {TABELA}
      </ListaPaginada>,
    );

    expect(screen.getByRole('alert')).toHaveTextContent('Não foi possível carregar os clientes.');
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(aoTentarDeNovo).toHaveBeenCalledOnce();
  });
});

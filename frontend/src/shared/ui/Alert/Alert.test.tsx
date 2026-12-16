import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Alert } from './Alert';

describe('Alert', () => {
  it('erro é anunciado na hora, com role="alert"', () => {
    render(<Alert tom="danger">E-mail ou senha incorretos.</Alert>);

    expect(screen.getByRole('alert')).toHaveTextContent('E-mail ou senha incorretos.');
  });

  it('atenção é anunciada sem interromper, com role="status"', () => {
    render(<Alert tom="warning">Sessão expirada. Entrar novamente para continuar.</Alert>);

    expect(screen.getByRole('status')).toHaveTextContent('Sessão expirada.');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('o ícone é decorativo', () => {
    const { container } = render(<Alert tom="danger">Erro.</Alert>);

    expect(container.querySelector('svg')).toHaveAttribute('aria-hidden', 'true');
  });
});

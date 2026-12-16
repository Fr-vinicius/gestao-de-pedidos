import { http as rede, HttpResponse } from 'msw';
import { afterEach, describe, expect, it } from 'vitest';

import { encerrarSessao } from '@/shared/api/http';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { authApi } from './authApi';

usarServidorDeTeste();

afterEach(() => {
  encerrarSessao();
});

const SESSAO = { access_token: 'token-do-teste', expira_em: '2026-12-17T14:47:05.000Z' };

describe('authApi', () => {
  it('cadastrar envia o corpo com os nomes do JSON e guarda o token', async () => {
    let corpo: unknown = null;
    let autorizacao: string | null = null;
    servidor.use(
      rede.post('/api/auth/register', async ({ request }) => {
        corpo = await request.json();
        return HttpResponse.json(SESSAO, { status: 201 });
      }),
      rede.get('/api/auth/me', ({ request }) => {
        autorizacao = request.headers.get('Authorization');
        return HttpResponse.json({
          usuario: { id: 'u1', nome: 'Maria Souza', email: 'maria@exemplo.com' },
          conta: { id: 'c1', nome: 'Loja da Maria' },
        });
      }),
    );

    await authApi.cadastrar({
      nomeDaConta: 'Loja da Maria',
      nome: 'Maria Souza',
      email: 'maria@exemplo.com',
      senha: 'senha-segura',
    });
    const usuario = await authApi.obterUsuarioAtual();

    expect(corpo).toEqual({
      nome_da_conta: 'Loja da Maria',
      nome: 'Maria Souza',
      email: 'maria@exemplo.com',
      senha: 'senha-segura',
    });
    expect(autorizacao).toBe('Bearer token-do-teste');
    expect(usuario).toEqual({
      usuario: { id: 'u1', nome: 'Maria Souza', email: 'maria@exemplo.com' },
      conta: { id: 'c1', nome: 'Loja da Maria' },
    });
  });

  it('erros de validação do cadastro chegam com os nomes dos campos do formulário', async () => {
    servidor.use(
      rede.post('/api/auth/register', () =>
        HttpResponse.json(
          {
            title: 'Dados inválidos.',
            status: 400,
            errors: {
              nome_da_conta: ['Campo obrigatório.'],
              senha: ['Senha deve ter de 8 a 128 caracteres.'],
            },
          },
          { status: 400 },
        ),
      ),
    );

    await expect(
      authApi.cadastrar({ nomeDaConta: '', nome: 'Maria', email: 'm@e.com', senha: '1' }),
    ).rejects.toMatchObject({
      status: 400,
      erros: {
        nomeDaConta: ['Campo obrigatório.'],
        senha: ['Senha deve ter de 8 a 128 caracteres.'],
      },
    });
  });

  it('e-mail já cadastrado vira erro do campo de e-mail', async () => {
    const titulo = 'E-mail já cadastrado. Entrar com este e-mail ou usar outro.';
    servidor.use(
      rede.post('/api/auth/register', () =>
        HttpResponse.json(
          { title: titulo, status: 409, codigo: 'usuario.email_ja_cadastrado' },
          { status: 409 },
        ),
      ),
    );

    await expect(
      authApi.cadastrar({
        nomeDaConta: 'Loja',
        nome: 'Maria',
        email: 'm@e.com',
        senha: '12345678',
      }),
    ).rejects.toMatchObject({ status: 409, erros: { email: [titulo] } });
  });

  it('obterUsuarioAtual recusa resposta fora do formato', async () => {
    servidor.use(rede.get('/api/auth/me', () => HttpResponse.json({ usuario: null })));

    await expect(authApi.obterUsuarioAtual()).rejects.toThrow();
  });
});

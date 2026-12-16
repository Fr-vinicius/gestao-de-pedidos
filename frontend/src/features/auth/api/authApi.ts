import { z } from 'zod';

import {
  aoPerderSessao,
  encerrarSessao,
  http,
  iniciarSessao,
  renovarSessao,
} from '@/shared/api/http';
import type { components } from '@/shared/api/schema';
import { ErroDaApi, type ErrosPorCampo } from '@/shared/model/erroDaApi';

import type { DadosDeCadastro, DadosDeEntrada, UsuarioAtual } from '../model/sessao';

type EntrarRequest = components['schemas']['EntrarRequest'];
type RegistrarContaRequest = components['schemas']['RegistrarContaRequest'];
type SessaoAtualResponse = components['schemas']['SessaoAtualResponse'];

const esquemaDaSessaoAtual = z.object({
  usuario: z.object({ id: z.string(), nome: z.string(), email: z.string() }),
  conta: z.object({ id: z.string(), nome: z.string() }),
}) satisfies z.ZodType<SessaoAtualResponse>;

// Os erros da API chegam com os nomes do JSON; o formulário conhece os campos pelo nome do modelo.
const CAMPOS_DO_CADASTRO: Record<string, keyof DadosDeCadastro> = {
  nome_da_conta: 'nomeDaConta',
  nome: 'nome',
  email: 'email',
  senha: 'senha',
};

const EMAIL_JA_CADASTRADO = 'usuario.email_ja_cadastrado';

function comCamposDoCadastro(erro: unknown): never {
  if (!(erro instanceof ErroDaApi)) {
    throw erro;
  }
  // O 409 de e-mail repetido não traz `errors`, mas é um problema do campo de e-mail.
  if (erro.codigo === EMAIL_JA_CADASTRADO) {
    throw erro.comErros({ email: [erro.titulo] });
  }
  const erros: Record<string, readonly string[]> = {};
  for (const [campoDoJson, mensagens] of Object.entries(erro.erros)) {
    erros[CAMPOS_DO_CADASTRO[campoDoJson] ?? campoDoJson] = mensagens;
  }
  throw erro.comErros(erros satisfies ErrosPorCampo);
}

function usuarioAtualDeDto(dto: SessaoAtualResponse): UsuarioAtual {
  return {
    usuario: { id: dto.usuario.id, nome: dto.usuario.nome, email: dto.usuario.email },
    conta: { id: dto.conta.id, nome: dto.conta.nome },
  };
}

export const authApi = {
  async entrar(dados: DadosDeEntrada): Promise<void> {
    const corpo: EntrarRequest = { email: dados.email, senha: dados.senha };
    iniciarSessao(await http.post('/auth/login', corpo, { autenticada: false }));
  },

  async cadastrar(dados: DadosDeCadastro): Promise<void> {
    const corpo: RegistrarContaRequest = {
      nome_da_conta: dados.nomeDaConta,
      nome: dados.nome,
      email: dados.email,
      senha: dados.senha,
    };
    const resposta = await http
      .post('/auth/register', corpo, { autenticada: false })
      .catch(comCamposDoCadastro);
    iniciarSessao(resposta);
  },

  /** Recupera a sessão pelo cookie de refresh, ao abrir a tela ou depois de um F5. */
  restaurar: (): Promise<void> => renovarSessao(),

  async sair(): Promise<void> {
    await http.post('/auth/logout');
    encerrarSessao();
  },

  async obterUsuarioAtual(): Promise<UsuarioAtual> {
    return usuarioAtualDeDto(esquemaDaSessaoAtual.parse(await http.get('/auth/me')));
  },

  aoPerderSessao,
};

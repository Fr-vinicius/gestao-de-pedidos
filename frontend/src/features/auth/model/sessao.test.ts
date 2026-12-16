import { describe, expect, it } from 'vitest';

import { cadastroSchema, destinoDepoisDeEntrar, entradaSchema } from './sessao';

describe('entradaSchema', () => {
  it('pede e-mail válido e senha, sem conferir o tamanho da senha', () => {
    const resultado = entradaSchema.safeParse({ email: 'maria', senha: '' });

    expect(resultado.success).toBe(false);
    expect(resultado.error?.flatten().fieldErrors).toEqual({
      email: ['E-mail inválido. Use o formato nome@dominio.com.'],
      senha: ['Campo obrigatório.'],
    });
    expect(entradaSchema.safeParse({ email: 'maria@exemplo.com', senha: '1' }).success).toBe(true);
  });
});

describe('cadastroSchema', () => {
  it('usa as mensagens do backend em cada campo', () => {
    const resultado = cadastroSchema.safeParse({
      nomeDaConta: '',
      nome: 'a'.repeat(121),
      email: 'maria@',
      senha: '1234567',
    });

    expect(resultado.error?.flatten().fieldErrors).toEqual({
      nomeDaConta: ['Campo obrigatório.'],
      nome: ['Use no máximo 120 caracteres.'],
      email: ['E-mail inválido. Use o formato nome@dominio.com.'],
      senha: ['Senha deve ter de 8 a 128 caracteres.'],
    });
  });
});

describe('destinoDepoisDeEntrar', () => {
  it('volta para a rota que a pessoa tentou abrir', () => {
    expect(destinoDepoisDeEntrar({ de: '/clientes?busca=maria' }, '/pedidos')).toBe(
      '/clientes?busca=maria',
    );
  });

  it('sem rota guardada, vai para a inicial', () => {
    expect(destinoDepoisDeEntrar(null, '/pedidos')).toBe('/pedidos');
    expect(destinoDepoisDeEntrar({}, '/pedidos')).toBe('/pedidos');
    expect(destinoDepoisDeEntrar({ de: 42 }, '/pedidos')).toBe('/pedidos');
  });

  it('nunca leva a outro site', () => {
    expect(destinoDepoisDeEntrar({ de: 'https://outro.site' }, '/pedidos')).toBe('/pedidos');
    expect(destinoDepoisDeEntrar({ de: '//outro.site' }, '/pedidos')).toBe('/pedidos');
    expect(destinoDepoisDeEntrar({ de: '/\\outro.site' }, '/pedidos')).toBe('/pedidos');
  });
});

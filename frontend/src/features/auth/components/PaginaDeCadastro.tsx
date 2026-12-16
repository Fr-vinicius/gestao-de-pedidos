import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useLocation } from 'react-router';

import { aplicarErrosNosCampos } from '@/shared/lib/formulario';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { TextField } from '@/shared/ui/TextField/TextField';

import { useCadastrar } from '../hooks/useAcesso';
import { cadastroSchema, type DadosDeCadastro } from '../model/sessao';
import estilos from './Acesso.module.css';
import { LayoutDeAcesso } from './LayoutDeAcesso';

const CAMPOS = ['nomeDaConta', 'nome', 'email', 'senha'] as const;

export function PaginaDeCadastro({ entrada }: { entrada: string }) {
  const local = useLocation();
  const cadastrar = useCadastrar();
  const [erroGeral, setErroGeral] = useState<string | null>(null);
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<DadosDeCadastro>({
    resolver: zodResolver(cadastroSchema),
    mode: 'onTouched',
    defaultValues: { nomeDaConta: '', nome: '', email: '', senha: '' },
  });

  const enviar = handleSubmit((dados) => {
    setErroGeral(null);
    cadastrar.mutate(dados, {
      onError: (erro) => {
        if (!aplicarErrosNosCampos(erro, setError, CAMPOS)) {
          setErroGeral(textoDoErro(erro));
        }
      },
    });
  });

  return (
    <LayoutDeAcesso
      titulo="Criar conta"
      descricao="Cada conta tem os próprios clientes, produtos e pedidos."
      alternativa={
        <Link to={entrada} state={local.state}>
          Entrar com uma conta existente
        </Link>
      }
    >
      <form className={estilos.formulario} onSubmit={enviar} noValidate>
        {erroGeral && <Alert tom="danger">{erroGeral}</Alert>}
        <TextField
          rotulo="Nome da conta"
          ajuda="Nome da empresa ou da loja."
          autoComplete="organization"
          maxLength={120}
          obrigatorio
          erro={errors.nomeDaConta?.message}
          {...register('nomeDaConta')}
        />
        <TextField
          rotulo="Nome"
          autoComplete="name"
          maxLength={120}
          obrigatorio
          erro={errors.nome?.message}
          {...register('nome')}
        />
        <TextField
          rotulo="E-mail"
          type="email"
          autoComplete="email"
          inputMode="email"
          obrigatorio
          erro={errors.email?.message}
          {...register('email')}
        />
        <TextField
          rotulo="Senha"
          type="password"
          autoComplete="new-password"
          ajuda="De 8 a 128 caracteres."
          maxLength={128}
          obrigatorio
          erro={errors.senha?.message}
          {...register('senha')}
        />
        <Button
          className={estilos.envio}
          type="submit"
          larguraTotal
          carregando={cadastrar.isPending}
        >
          {cadastrar.isPending ? 'Criando conta…' : 'Criar conta'}
        </Button>
      </form>
    </LayoutDeAcesso>
  );
}

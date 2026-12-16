import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useLocation } from 'react-router';

import { aplicarErrosNosCampos } from '@/shared/lib/formulario';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { TextField } from '@/shared/ui/TextField/TextField';

import { useEntrar } from '../hooks/useAcesso';
import { useSessao } from '../hooks/useSessao';
import { type DadosDeEntrada, entradaSchema } from '../model/sessao';
import estilos from './Acesso.module.css';
import { LayoutDeAcesso } from './LayoutDeAcesso';

const CAMPOS = ['email', 'senha'] as const;

export function PaginaDeEntrada({ cadastro }: { cadastro: string }) {
  const { estado } = useSessao();
  const local = useLocation();
  const entrar = useEntrar();
  const [erroGeral, setErroGeral] = useState<string | null>(null);
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<DadosDeEntrada>({
    resolver: zodResolver(entradaSchema),
    mode: 'onTouched',
    defaultValues: { email: '', senha: '' },
  });

  const enviar = handleSubmit((dados) => {
    setErroGeral(null);
    entrar.mutate(dados, {
      onError: (erro) => {
        if (!aplicarErrosNosCampos(erro, setError, CAMPOS)) {
          setErroGeral(textoDoErro(erro));
        }
      },
    });
  });

  const sessaoExpirada = estado.tipo === 'anonima' && estado.motivo === 'expirada';

  return (
    <LayoutDeAcesso
      titulo="Entrar"
      descricao="Acesso aos pedidos, clientes e produtos da conta."
      alternativa={
        <Link to={cadastro} state={local.state}>
          Criar uma conta nova
        </Link>
      }
    >
      <form className={estilos.formulario} onSubmit={enviar} noValidate>
        {erroGeral && <Alert tom="danger">{erroGeral}</Alert>}
        {!erroGeral && sessaoExpirada && (
          <Alert tom="warning">Sessão expirada. Entrar novamente para continuar.</Alert>
        )}
        <TextField
          rotulo="E-mail"
          type="email"
          autoComplete="username"
          inputMode="email"
          obrigatorio
          erro={errors.email?.message}
          {...register('email')}
        />
        <TextField
          rotulo="Senha"
          type="password"
          autoComplete="current-password"
          obrigatorio
          erro={errors.senha?.message}
          {...register('senha')}
        />
        <Button className={estilos.envio} type="submit" larguraTotal carregando={entrar.isPending}>
          {entrar.isPending ? 'Entrando…' : 'Entrar'}
        </Button>
      </form>
    </LayoutDeAcesso>
  );
}

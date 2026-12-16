import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { useBlocker, useLocation, useNavigate } from 'react-router';

import { SelectDeCliente } from '@/features/clientes';
import { SelectDeProduto } from '@/features/produtos';
import { formatarMoeda } from '@/shared/lib/formatadores';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog/ConfirmDialog';
import { FormFooter } from '@/shared/ui/FormFooter/FormFooter';
import { FormSection } from '@/shared/ui/FormSection/FormSection';
import { MoneyField } from '@/shared/ui/MoneyField/MoneyField';
import { useToast } from '@/shared/ui/Toast/useToast';

import { useCriarPedido } from '../hooks/useCriarPedido';
import {
  type Ambiguidade,
  CAMPOS_DO_NOVO_PEDIDO,
  type FalhaAoCriarPedido,
  FORMULARIO_VAZIO,
  type FormularioDoNovoPedido,
  type NovoPedido,
  novoPedidoSchema,
  secoesCompletas,
} from '../model/novoPedido';
import estilos from './PaginaDeNovoPedido.module.css';

/** As duas seções do formulário, Cliente e Produto e valor, ambas com campo obrigatório. */
const SECOES_OBRIGATORIAS = 2;

function ajudaDoValor(produto: FormularioDoNovoPedido['produto'], preco: number | null) {
  return produto?.tipo === 'existente' && preco !== null
    ? `Preço de cadastro: ${formatarMoeda(preco)}.`
    : undefined;
}

/**
 * Novo pedido no formulário em seções. O cliente e o produto vêm de um seletor com busca: o id do
 * cadastro escolhido na lista, ou o texto digitado, que a API resolve pelo nome. O valor começa com o
 * preço do produto escolhido na lista.
 */
export function PaginaDeNovoPedido() {
  const navegar = useNavigate();
  const local = useLocation();
  // Os filtros da lista de onde se veio: cancelar e criar voltam para ela como estava.
  const daLista = (local.state as { lista?: string } | null)?.lista;
  const { mostrar } = useToast();
  const criar = useCriarPedido();
  const [erroGeral, setErroGeral] = useState<string | null>(null);
  const [ambiguidade, setAmbiguidade] = useState<{ versao: number; dados: Ambiguidade } | null>(
    null,
  );
  const [precoDoProduto, setPrecoDoProduto] = useState<number | null>(null);

  const { control, handleSubmit, setError, setValue, formState } = useForm<
    FormularioDoNovoPedido,
    unknown,
    NovoPedido
  >({
    resolver: zodResolver(novoPedidoSchema),
    mode: 'onTouched',
    defaultValues: FORMULARIO_VAZIO,
  });
  // Lido no render: o formState do React Hook Form só acompanha o que o render lê.
  const { isDirty } = formState;
  const [cliente, produto, valor] = useWatch({ control, name: CAMPOS_DO_NOVO_PEDIDO });
  const completas = secoesCompletas({ cliente, produto, valor });
  const quantasCompletas = Number(completas.cliente) + Number(completas.produtoEValor);

  // Sair com dados preenchidos (Cancelar, o menu, o voltar do navegador) pede confirmação. A ida
  // para o pedido recém-criado leva o id dele no state e passa; a lista usa o id para o destaque.
  const bloqueio = useBlocker(
    ({ currentLocation, nextLocation }) =>
      isDirty &&
      currentLocation.pathname !== nextLocation.pathname &&
      !(nextLocation.state as { pedidoCriado?: string } | null)?.pedidoCriado,
  );

  function aoFalhar(falha: FalhaAoCriarPedido) {
    if (falha.ambiguidade) {
      setValue(falha.ambiguidade.campo, null, { shouldDirty: true });
      setAmbiguidade((atual) => ({
        versao: (atual?.versao ?? 0) + 1,
        dados: falha.ambiguidade as Ambiguidade,
      }));
    }
    let primeiro = true;
    for (const campo of CAMPOS_DO_NOVO_PEDIDO) {
      const mensagem = falha.erros[campo];
      if (mensagem) {
        setError(
          campo,
          { type: 'api', message: mensagem },
          { shouldFocus: primeiro && !falha.ambiguidade },
        );
        primeiro = false;
      }
    }
    setErroGeral(falha.geral);
  }

  const enviar = handleSubmit((dados) => {
    setErroGeral(null);
    criar.enviar(dados, {
      aoCriar: (pedido) => {
        mostrar({ tom: 'neutro', titulo: 'Pedido criado' });
        void navegar(
          { pathname: `../${pedido.id}`, search: daLista ?? '' },
          { replace: true, state: { pedidoCriado: pedido.id, daLista: daLista !== undefined } },
        );
      },
      aoFalhar,
    });
  });

  const candidatosDe = <C extends Ambiguidade['campo']>(campo: C) =>
    ambiguidade?.dados.campo === campo
      ? (ambiguidade.dados.candidatos as Extract<Ambiguidade, { campo: C }>['candidatos'])
      : undefined;
  const chaveDo = (campo: Ambiguidade['campo']) =>
    ambiguidade?.dados.campo === campo ? `${campo}-${ambiguidade.versao}` : campo;

  return (
    <form className={estilos.cartao} onSubmit={enviar} noValidate>
      <div className={estilos.cabecalho}>
        <h1 className={estilos.titulo}>Novo pedido</h1>
        <p className={estilos.legenda}>
          <span className={estilos.asterisco} aria-hidden="true">
            *
          </span>{' '}
          obrigatório
        </p>
      </div>

      {erroGeral && (
        <div className={estilos.alerta}>
          <Alert tom="danger">{erroGeral}</Alert>
        </div>
      )}

      <FormSection titulo="Cliente" completa={completas.cliente}>
        <Controller
          control={control}
          name="cliente"
          render={({ field, fieldState }) => (
            <SelectDeCliente
              key={chaveDo('cliente')}
              ref={field.ref}
              valor={field.value}
              aoMudar={field.onChange}
              aoSair={field.onBlur}
              erro={fieldState.error?.message}
              candidatos={candidatosDe('cliente')}
            />
          )}
        />
      </FormSection>

      <FormSection titulo="Produto e valor" completa={completas.produtoEValor}>
        <Controller
          control={control}
          name="produto"
          render={({ field, fieldState }) => (
            <SelectDeProduto
              key={chaveDo('produto')}
              ref={field.ref}
              valor={field.value}
              aoMudar={(escolha, preco) => {
                field.onChange(escolha);
                setPrecoDoProduto(preco);
                // Só a escolha na lista preenche o valor; o texto digitado deixa o valor como está.
                if (preco !== null) {
                  setValue('valor', preco, { shouldDirty: true, shouldValidate: true });
                }
              }}
              aoSair={field.onBlur}
              erro={fieldState.error?.message}
              candidatos={candidatosDe('produto')}
            />
          )}
        />
        <Controller
          control={control}
          name="valor"
          render={({ field, fieldState }) => (
            <MoneyField
              ref={field.ref}
              rotulo="Valor"
              obrigatorio
              valor={field.value}
              aoMudar={field.onChange}
              aoSair={field.onBlur}
              ajuda={ajudaDoValor(produto, precoDoProduto)}
              erro={fieldState.error?.message}
            />
          )}
        />
      </FormSection>

      <FormFooter completas={quantasCompletas} total={SECOES_OBRIGATORIAS}>
        <Button
          variante="outline"
          onClick={() => void navegar({ pathname: '..', search: daLista ?? '' })}
        >
          Cancelar
        </Button>
        <Button
          type="submit"
          carregando={criar.enviando}
          disabled={quantasCompletas < SECOES_OBRIGATORIAS}
        >
          {criar.enviando ? 'Criando…' : 'Criar pedido'}
        </Button>
      </FormFooter>

      {bloqueio.state === 'blocked' && (
        <ConfirmDialog
          titulo="Sair sem criar o pedido?"
          descricao="Os dados preenchidos serão descartados."
          rotuloCancelar="Continuar editando"
          rotuloConfirmar="Descartar pedido"
          aoCancelar={() => bloqueio.reset()}
          aoConfirmar={() => bloqueio.proceed()}
        />
      )}
    </form>
  );
}

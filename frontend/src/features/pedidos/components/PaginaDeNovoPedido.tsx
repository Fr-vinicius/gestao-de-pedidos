import { zodResolver } from '@hookform/resolvers/zod';
import { X } from 'lucide-react';
import { useState } from 'react';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { useBlocker, useLocation, useNavigate } from 'react-router';

import { SelectDeCliente } from '@/features/clientes';
import { SelectDeProduto } from '@/features/produtos';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog/ConfirmDialog';
import { FormFooter } from '@/shared/ui/FormFooter/FormFooter';
import { FormSection } from '@/shared/ui/FormSection/FormSection';
import { IconButton } from '@/shared/ui/IconButton/IconButton';
import { MoneyField } from '@/shared/ui/MoneyField/MoneyField';
import { useToast } from '@/shared/ui/Toast/useToast';

import { useCriarPedido } from '../hooks/useCriarPedido';
import {
  CAMPOS_DO_NOVO_PEDIDO,
  type FalhaAoCriarPedido,
  FORMULARIO_VAZIO,
  type FormularioDoNovoPedido,
  formularioCompleto,
  type NovoPedido,
  novoPedidoSchema,
} from '../model/novoPedido';
import estilos from './PaginaDeNovoPedido.module.css';
import { ResumoDoNovoPedido } from './ResumoDoNovoPedido';

/**
 * Novo pedido. O cliente e o produto vêm de um seletor com busca: o id do cadastro escolhido na
 * lista, ou o texto digitado, que vira um cadastro novo. O valor começa com o preço do produto
 * escolhido na lista. Ao lado do formulário, o resumo repete o que já foi preenchido.
 */
export function PaginaDeNovoPedido() {
  const navegar = useNavigate();
  const local = useLocation();
  // Os filtros da lista de onde se veio: cancelar e criar voltam para ela como estava.
  const daLista = (local.state as { lista?: string } | null)?.lista;
  const { mostrar } = useToast();
  const criar = useCriarPedido();
  const [erroGeral, setErroGeral] = useState<string | null>(null);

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
  const completo = formularioCompleto({ cliente, produto, valor });

  // Sair com dados preenchidos (Cancelar, o menu, o voltar do navegador) pede confirmação. A ida
  // para o pedido recém-criado leva o id dele no state e passa; a lista usa o id para o destaque.
  const bloqueio = useBlocker(
    ({ currentLocation, nextLocation }) =>
      isDirty &&
      currentLocation.pathname !== nextLocation.pathname &&
      !(nextLocation.state as { pedidoCriado?: string } | null)?.pedidoCriado,
  );

  function aoFalhar(falha: FalhaAoCriarPedido) {
    let primeiro = true;
    for (const campo of CAMPOS_DO_NOVO_PEDIDO) {
      const mensagem = falha.erros[campo];
      if (mensagem) {
        setError(campo, { type: 'api', message: mensagem }, { shouldFocus: primeiro });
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

  const voltar = () => void navegar({ pathname: '..', search: daLista ?? '' });

  return (
    <div className={estilos.grade}>
      <form className={estilos.cartao} onSubmit={enviar} noValidate>
        <div className={estilos.cabecalho}>
          <h1 className={estilos.titulo}>Novo pedido</h1>
          <IconButton rotulo="Fechar" icone={X} tamanho="sm" onClick={voltar} />
        </div>

        {erroGeral && (
          <div className={estilos.alerta}>
            <Alert tom="danger">{erroGeral}</Alert>
          </div>
        )}

        <FormSection>
          <Controller
            control={control}
            name="cliente"
            render={({ field, fieldState }) => (
              <SelectDeCliente
                ref={field.ref}
                valor={field.value}
                aoMudar={field.onChange}
                aoSair={field.onBlur}
                erro={fieldState.error?.message}
              />
            )}
          />
          <Controller
            control={control}
            name="produto"
            render={({ field, fieldState }) => (
              <SelectDeProduto
                ref={field.ref}
                valor={field.value}
                aoMudar={(escolha, preco) => {
                  field.onChange(escolha);
                  // Só a escolha na lista preenche o valor; o texto digitado deixa o valor como está.
                  if (preco !== null) {
                    setValue('valor', preco, { shouldDirty: true, shouldValidate: true });
                  }
                }}
                aoSair={field.onBlur}
                erro={fieldState.error?.message}
              />
            )}
          />
          <Controller
            control={control}
            name="valor"
            render={({ field, fieldState }) => (
              <div className={estilos.valor}>
                <MoneyField
                  ref={field.ref}
                  rotulo="Valor"
                  obrigatorio
                  valor={field.value}
                  aoMudar={field.onChange}
                  aoSair={field.onBlur}
                  erro={fieldState.error?.message}
                />
              </div>
            )}
          />
        </FormSection>

        <FormFooter>
          <Button variante="outline" onClick={voltar}>
            Cancelar
          </Button>
          <Button type="submit" carregando={criar.enviando} disabled={!completo}>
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
      <ResumoDoNovoPedido cliente={cliente} produto={produto} valor={valor} />
    </div>
  );
}

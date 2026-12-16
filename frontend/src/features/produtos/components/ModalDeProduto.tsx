import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { Controller, useForm, useWatch } from 'react-hook-form';

import type { FalhaDoFormulario } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog/ConfirmDialog';
import { FormFooter } from '@/shared/ui/FormFooter/FormFooter';
import { FormSection } from '@/shared/ui/FormSection/FormSection';
import { Modal } from '@/shared/ui/Modal/Modal';
import { MoneyField } from '@/shared/ui/MoneyField/MoneyField';
import { TextField } from '@/shared/ui/TextField/TextField';

import { useSalvarProduto } from '../hooks/useProdutos';
import {
  CAMPOS_DO_PRODUTO,
  type CampoDoProduto,
  type DadosDoProduto,
  type FormularioDoProduto,
  formularioDoProduto,
  type Produto,
  produtoSchema,
} from '../model/produto';
import estilos from './Cadastros.module.css';

interface ModalDeProdutoProps {
  /** Nulo no cadastro; o produto da linha na alteração. */
  produto: Produto | null;
  aoFechar: () => void;
  aoSalvar: (produto: Produto) => void;
}

/** Cadastro e alteração de produto, no formulário em seções com a seção única Identificação. */
export function ModalDeProduto({ produto, aoFechar, aoSalvar }: ModalDeProdutoProps) {
  const salvar = useSalvarProduto(produto);
  const [erroGeral, setErroGeral] = useState<string | null>(null);
  const [confirmandoSaida, setConfirmandoSaida] = useState(false);
  const { register, control, handleSubmit, setError, formState } = useForm<
    FormularioDoProduto,
    unknown,
    DadosDoProduto
  >({
    resolver: zodResolver(produtoSchema),
    mode: 'onTouched',
    defaultValues: formularioDoProduto(produto),
  });
  // Lidos no render: o formState do React Hook Form só acompanha o que o render lê.
  const { isDirty, errors } = formState;
  const [nome, preco] = useWatch({ control, name: CAMPOS_DO_PRODUTO });
  const completa = produtoSchema.safeParse({ nome, preco }).success;

  function pedirParaFechar() {
    if (isDirty) {
      setConfirmandoSaida(true);
    } else {
      aoFechar();
    }
  }

  function aoFalhar(falha: FalhaDoFormulario<CampoDoProduto>) {
    let primeiro = true;
    for (const campo of CAMPOS_DO_PRODUTO) {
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
    salvar.enviar(dados, { aoSalvar, aoFalhar });
  });

  return (
    <>
      <Modal
        titulo={produto ? 'Editar produto' : 'Novo produto'}
        aoFechar={pedirParaFechar}
        bloqueado={salvar.enviando}
      >
        <form onSubmit={enviar} noValidate>
          {erroGeral && (
            <div className={estilos.alerta}>
              <Alert tom="danger">{erroGeral}</Alert>
            </div>
          )}
          <FormSection titulo="Identificação" completa={completa}>
            <TextField
              rotulo="Nome"
              obrigatorio
              maxLength={120}
              autoComplete="off"
              erro={errors.nome?.message}
              {...register('nome')}
            />
            <Controller
              control={control}
              name="preco"
              render={({ field, fieldState }) => (
                <MoneyField
                  ref={field.ref}
                  rotulo="Preço"
                  obrigatorio
                  valor={field.value}
                  aoMudar={field.onChange}
                  aoSair={field.onBlur}
                  erro={fieldState.error?.message}
                />
              )}
            />
          </FormSection>
          <FormFooter completas={Number(completa)} total={1}>
            <Button variante="outline" disabled={salvar.enviando} onClick={pedirParaFechar}>
              Cancelar
            </Button>
            <Button type="submit" carregando={salvar.enviando} disabled={!completa}>
              {salvar.enviando ? 'Salvando…' : 'Salvar produto'}
            </Button>
          </FormFooter>
        </form>
      </Modal>

      {confirmandoSaida && (
        <ConfirmDialog
          titulo="Sair sem salvar o produto?"
          descricao="Os dados preenchidos serão descartados."
          rotuloCancelar="Continuar editando"
          rotuloConfirmar="Descartar alterações"
          aoCancelar={() => setConfirmandoSaida(false)}
          aoConfirmar={aoFechar}
        />
      )}
    </>
  );
}

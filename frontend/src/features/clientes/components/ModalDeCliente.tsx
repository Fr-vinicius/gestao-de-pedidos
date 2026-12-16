import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm, useWatch } from 'react-hook-form';

import type { FalhaDoFormulario } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog/ConfirmDialog';
import { FormFooter } from '@/shared/ui/FormFooter/FormFooter';
import { FormSection } from '@/shared/ui/FormSection/FormSection';
import { Modal } from '@/shared/ui/Modal/Modal';
import { TextField } from '@/shared/ui/TextField/TextField';

import { useSalvarCliente } from '../hooks/useClientes';
import {
  CAMPOS_DO_CLIENTE,
  type CampoDoCliente,
  type Cliente,
  clienteSchema,
  type DadosDoCliente,
  type FormularioDoCliente,
  formularioDoCliente,
} from '../model/cliente';
import estilos from './Cadastros.module.css';

interface ModalDeClienteProps {
  /** Nulo no cadastro; o cliente da linha na alteração. */
  cliente: Cliente | null;
  aoFechar: () => void;
  aoSalvar: (cliente: Cliente) => void;
}

/** Cadastro e alteração de cliente, no formulário em seções com a seção única Identificação. */
export function ModalDeCliente({ cliente, aoFechar, aoSalvar }: ModalDeClienteProps) {
  const salvar = useSalvarCliente(cliente);
  const [erroGeral, setErroGeral] = useState<string | null>(null);
  const [confirmandoSaida, setConfirmandoSaida] = useState(false);
  const { register, control, handleSubmit, setError, formState } = useForm<
    FormularioDoCliente,
    unknown,
    DadosDoCliente
  >({
    resolver: zodResolver(clienteSchema),
    mode: 'onTouched',
    defaultValues: formularioDoCliente(cliente),
  });
  // Lidos no render: o formState do React Hook Form só acompanha o que o render lê.
  const { isDirty, errors } = formState;
  const [nome, email] = useWatch({ control, name: CAMPOS_DO_CLIENTE });
  const completa = clienteSchema.safeParse({ nome, email }).success;

  function pedirParaFechar() {
    if (isDirty) {
      setConfirmandoSaida(true);
    } else {
      aoFechar();
    }
  }

  function aoFalhar(falha: FalhaDoFormulario<CampoDoCliente>) {
    let primeiro = true;
    for (const campo of CAMPOS_DO_CLIENTE) {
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
        titulo={cliente ? 'Editar cliente' : 'Novo cliente'}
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
            <TextField
              rotulo="E-mail"
              type="email"
              maxLength={254}
              autoComplete="off"
              erro={errors.email?.message}
              {...register('email')}
            />
          </FormSection>
          <FormFooter completas={Number(completa)} total={1}>
            <Button variante="outline" disabled={salvar.enviando} onClick={pedirParaFechar}>
              Cancelar
            </Button>
            <Button type="submit" carregando={salvar.enviando} disabled={!completa}>
              {salvar.enviando ? 'Salvando…' : 'Salvar cliente'}
            </Button>
          </FormFooter>
        </form>
      </Modal>

      {confirmandoSaida && (
        <ConfirmDialog
          titulo="Sair sem salvar o cliente?"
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

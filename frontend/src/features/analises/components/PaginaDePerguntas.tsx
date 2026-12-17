import { zodResolver } from '@hookform/resolvers/zod';
import { PowerOff } from 'lucide-react';
import { useForm } from 'react-hook-form';

import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';
import { PageHeader } from '@/shared/ui/PageHeader/PageHeader';
import { Skeleton } from '@/shared/ui/Skeleton/Skeleton';
import { TextField } from '@/shared/ui/TextField/TextField';

import { usePergunta } from '../hooks/usePergunta';
import {
  EXEMPLOS,
  type FormularioDaPergunta,
  perguntaSchema,
  TAMANHO_MAXIMO_DA_PERGUNTA,
} from '../model/pergunta';
import estilos from './PaginaDePerguntas.module.css';
import { RespostaComConsultas } from './RespostaComConsultas';

/** Perguntas em linguagem natural sobre os pedidos da conta, respondidas com os dados dela. */
export function PaginaDePerguntas() {
  const pergunta = usePergunta();
  const { register, handleSubmit, setValue, formState } = useForm<FormularioDaPergunta>({
    resolver: zodResolver(perguntaSchema),
    defaultValues: { pergunta: '' },
  });
  const bloqueado = pergunta.enviando || pergunta.desativado !== null;

  const enviar = handleSubmit(({ pergunta: texto }) => pergunta.enviar(texto.trim()));

  function perguntarExemplo(exemplo: string) {
    setValue('pergunta', exemplo, { shouldValidate: true });
    void enviar();
  }

  return (
    <>
      <PageHeader titulo="Perguntas" />

      <div className={estilos.conteudo}>
        {pergunta.desativado && (
          <section className={`${estilos.cartao} ${estilos.desativado}`} role="status">
            <PowerOff className={estilos.iconeDesativado} size={20} aria-hidden="true" />
            <p className={estilos.explicacao}>{pergunta.desativado}</p>
          </section>
        )}

        <section className={estilos.cartao} aria-label="Nova pergunta">
          <form className={estilos.formulario} onSubmit={enviar} noValidate>
            <TextField
              className={estilos.campo}
              rotulo="Pergunta"
              ajuda={`Até ${TAMANHO_MAXIMO_DA_PERGUNTA} caracteres.`}
              maxLength={TAMANHO_MAXIMO_DA_PERGUNTA}
              autoComplete="off"
              disabled={pergunta.desativado !== null}
              erro={formState.errors.pergunta?.message}
              {...register('pergunta')}
            />
            <Button type="submit" carregando={pergunta.enviando} disabled={bloqueado}>
              {pergunta.enviando ? 'Consultando…' : 'Enviar pergunta'}
            </Button>
          </form>

          <div className={estilos.exemplos} role="group" aria-labelledby="exemplos-de-perguntas">
            <p id="exemplos-de-perguntas" className={estilos.rotuloDosExemplos}>
              Exemplos
            </p>
            <ul className={estilos.listaDeExemplos}>
              {EXEMPLOS.map((exemplo) => (
                <li key={exemplo}>
                  <button
                    type="button"
                    className={estilos.exemplo}
                    disabled={bloqueado}
                    onClick={() => perguntarExemplo(exemplo)}
                  >
                    {exemplo}
                  </button>
                </li>
              ))}
            </ul>
          </div>
        </section>

        <div aria-live="polite" aria-busy={pergunta.enviando || undefined}>
          {pergunta.enviando && (
            <section className={estilos.cartao} aria-label="Consultando os pedidos">
              <div className={estilos.carregando}>
                <Skeleton forma="titulo" largura="30%" />
                <Skeleton largura="90%" />
                <Skeleton largura="60%" />
              </div>
            </section>
          )}
          {!pergunta.enviando && pergunta.erro && (
            <Alert tom="danger">{textoDoErro(pergunta.erro)}</Alert>
          )}
          {!pergunta.enviando && pergunta.resposta && (
            <RespostaComConsultas resposta={pergunta.resposta} />
          )}
        </div>
      </div>
    </>
  );
}

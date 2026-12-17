import { MessageCircle, SendHorizontal, X } from 'lucide-react';
import { type KeyboardEvent, useEffect, useId, useRef, useState } from 'react';

import { IconButton } from '@/shared/ui/IconButton/IconButton';

import type { useConversa } from '../hooks/useConversa';
import { TAMANHO_MAXIMO_DA_PERGUNTA } from '../model/pergunta';
import estilos from './Assistente.module.css';
import { MensagensDaConversa } from './MensagensDaConversa';

interface PainelDoAssistenteProps {
  conversa: ReturnType<typeof useConversa>;
  aoFechar: () => void;
}

/** O painel de conversa: cabeçalho com o fechar, as falas e o campo da pergunta. Esc fecha. */
export function PainelDoAssistente({ conversa, aoFechar }: PainelDoAssistenteProps) {
  const [texto, setTexto] = useState('');
  const painel = useRef<HTMLElement>(null);
  const campo = useRef<HTMLTextAreaElement>(null);
  const idDoTitulo = useId();
  const travado = conversa.desativado !== null;

  // Ao abrir, o foco vai para o campo; com o módulo desligado o campo está travado, e vai para o painel.
  useEffect(() => {
    const alvo = campo.current && !campo.current.disabled ? campo.current : painel.current;
    alvo?.focus();
  }, []);

  function enviar(pergunta: string) {
    if (conversa.enviar(pergunta)) {
      setTexto('');
      campo.current?.focus();
    }
  }

  function aoTeclarNoCampo(evento: KeyboardEvent<HTMLTextAreaElement>) {
    // Enter envia; Shift+Enter quebra a linha; Enter que confirma um acento composto não envia.
    if (evento.key === 'Enter' && !evento.shiftKey && !evento.nativeEvent.isComposing) {
      evento.preventDefault();
      enviar(texto);
    }
  }

  function aoTeclarNoPainel(evento: KeyboardEvent<HTMLElement>) {
    if (evento.key === 'Escape') {
      evento.stopPropagation();
      aoFechar();
    }
  }

  return (
    <section
      ref={painel}
      className={estilos.painel}
      role="dialog"
      aria-labelledby={idDoTitulo}
      tabIndex={-1}
      onKeyDown={aoTeclarNoPainel}
    >
      <header className={estilos.cabecalho}>
        <span className={estilos.marca} aria-hidden="true">
          <MessageCircle size={16} />
        </span>
        <h2 id={idDoTitulo} className={estilos.titulo}>
          Assistente
        </h2>
        <IconButton rotulo="Fechar assistente" icone={X} tamanho="sm" onClick={aoFechar} />
      </header>

      <MensagensDaConversa conversa={conversa} aoEscolherSugestao={enviar} />

      <form
        className={estilos.rodape}
        onSubmit={(evento) => {
          evento.preventDefault();
          enviar(texto);
        }}
      >
        <textarea
          ref={campo}
          className={estilos.campo}
          rows={1}
          aria-label="Pergunta"
          placeholder="Digitar pergunta"
          maxLength={TAMANHO_MAXIMO_DA_PERGUNTA}
          autoComplete="off"
          disabled={travado}
          value={texto}
          onChange={(evento) => setTexto(evento.target.value)}
          onKeyDown={aoTeclarNoCampo}
        />
        <button
          type="submit"
          className={estilos.enviar}
          aria-label="Enviar pergunta"
          disabled={travado || conversa.pensando || texto.trim() === ''}
        >
          <SendHorizontal size={16} aria-hidden="true" />
        </button>
      </form>
    </section>
  );
}

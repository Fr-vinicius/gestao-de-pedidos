import { MessageCircle } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';

import { useConversa } from '../hooks/useConversa';
import estilos from './Assistente.module.css';
import { PainelDoAssistente } from './PainelDoAssistente';

/**
 * O assistente flutuante: um botão redondo no canto inferior direito, em todas as telas com sessão,
 * que abre o painel de conversa no lugar dele. A conversa vive aqui, e não no painel, para continuar
 * quando o painel fecha e abre de novo.
 */
export function Assistente() {
  const [aberto, setAberto] = useState(false);
  const conversa = useConversa(aberto);
  const botao = useRef<HTMLButtonElement>(null);
  const devolverFoco = useRef(false);

  // O botão some enquanto o painel está aberto; ao fechar, o foco volta para ele.
  useEffect(() => {
    if (!aberto && devolverFoco.current) {
      devolverFoco.current = false;
      botao.current?.focus();
    }
  }, [aberto]);

  function fechar() {
    devolverFoco.current = true;
    setAberto(false);
  }

  if (aberto) {
    return <PainelDoAssistente conversa={conversa} aoFechar={fechar} />;
  }

  return (
    <button
      ref={botao}
      type="button"
      className={estilos.botao}
      aria-label="Abrir assistente"
      onClick={() => setAberto(true)}
    >
      <MessageCircle size={22} aria-hidden="true" />
      <span className={estilos.dica} aria-hidden="true">
        Perguntar sobre os pedidos
      </span>
    </button>
  );
}

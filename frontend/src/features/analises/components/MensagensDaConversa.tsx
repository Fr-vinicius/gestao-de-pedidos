import { PowerOff } from 'lucide-react';

import type { useConversa } from '../hooks/useConversa';
import { EXEMPLOS } from '../model/pergunta';
import estilos from './Conversa.module.css';
import { RespostaComConsultas } from './RespostaComConsultas';

interface MensagensDaConversaProps {
  conversa: ReturnType<typeof useConversa>;
  aoEscolherSugestao: (pergunta: string) => void;
}

/**
 * As falas, presas ao fim da área (a mais nova sempre à vista, sem rolar por código): a saudação, as
 * sugestões enquanto a conversa está vazia, as perguntas e as respostas, e os pontos de "pensando".
 */
export function MensagensDaConversa({ conversa, aoEscolherSugestao }: MensagensDaConversaProps) {
  const { mensagens, pensando, desativado } = conversa;

  return (
    <div className={estilos.area} role="log" aria-live="polite" aria-label="Conversa">
      <div className={estilos.falas}>
        <p className={`${estilos.balao} ${estilos.doAssistente}`}>
          Perguntas sobre os pedidos desta conta, respondidas com os dados dela.
        </p>

        {desativado && (
          <p className={estilos.desativado} role="status">
            <PowerOff className={estilos.iconeDesativado} size={16} aria-hidden="true" />
            {desativado}
          </p>
        )}

        {mensagens.length === 0 && (
          <ul className={estilos.sugestoes} aria-label="Sugestões">
            {EXEMPLOS.map((exemplo) => (
              <li key={exemplo}>
                <button
                  type="button"
                  className={estilos.sugestao}
                  disabled={desativado !== null || pensando}
                  onClick={() => aoEscolherSugestao(exemplo)}
                >
                  {exemplo}
                </button>
              </li>
            ))}
          </ul>
        )}

        {mensagens.map((mensagem) => {
          switch (mensagem.tipo) {
            case 'pergunta':
              return (
                <p key={mensagem.id} className={`${estilos.balao} ${estilos.daPessoa}`}>
                  {mensagem.texto}
                </p>
              );
            case 'resposta':
              return <RespostaComConsultas key={mensagem.id} resposta={mensagem.resposta} />;
            case 'erro':
              return (
                <p key={mensagem.id} className={`${estilos.balao} ${estilos.deErro}`}>
                  {mensagem.texto}
                </p>
              );
          }
        })}

        {pensando && (
          <div className={`${estilos.balao} ${estilos.doAssistente}`}>
            <span className="visualmente-oculto">Consultando os pedidos…</span>
            <span className={estilos.pontos} aria-hidden="true">
              <span />
              <span />
              <span />
            </span>
          </div>
        )}
      </div>
    </div>
  );
}

import { X } from 'lucide-react';
import { type ReactNode, useCallback, useEffect, useMemo, useRef, useState } from 'react';

import { useTema } from '@/shared/hooks/useTema';

import { IconButton } from '../IconButton/IconButton';
import estilos from './Toast.module.css';
import { ContextoDosToasts, type Toast } from './useToast';

/** Quanto tempo o aviso fica na tela, sem contar o tempo com o mouse ou o foco em cima. */
export const DURACAO_DO_TOAST_MS = 5000;
/** Avisos ao mesmo tempo na tela: o mais antigo sai quando chega o quarto. */
export const MAXIMO_DE_TOASTS = 3;

interface ToastNaFila {
  id: number;
  toast: Toast;
}

function ItemDoToast({
  id,
  toast,
  aoSumir,
}: {
  id: number;
  toast: Toast;
  aoSumir: (id: number) => void;
}) {
  const [pausado, setPausado] = useState(false);
  // O aviso usa o tema oposto ao da página (escuro no claro, claro no escuro): destaca-se do
  // conteúdo e de qualquer painel por cima dele sem cor própria.
  const { tema } = useTema();
  const restante = useRef(DURACAO_DO_TOAST_MS);

  useEffect(() => {
    if (pausado) {
      return;
    }
    const inicio = Date.now();
    const relogio = setTimeout(() => aoSumir(id), restante.current);
    return () => {
      clearTimeout(relogio);
      restante.current -= Date.now() - inicio;
    };
  }, [pausado, aoSumir, id]);

  const conteudo = (
    <>
      <span className={estilos.titulo}>
        {toast.ponto && (
          <span className={`${estilos.ponto} ${estilos[toast.ponto]}`} aria-hidden="true" />
        )}
        {toast.titulo}
      </span>
      {toast.descricao && <span className={estilos.descricao}>{toast.descricao}</span>}
    </>
  );
  const { aoClicar } = toast;

  return (
    <li
      className={toast.tom === 'erro' ? `${estilos.toast} ${estilos.erro}` : estilos.toast}
      role={toast.tom === 'erro' ? 'alert' : 'status'}
      aria-live={toast.tom === 'erro' ? 'assertive' : 'polite'}
      data-theme={tema === 'dark' ? 'light' : 'dark'}
      onMouseEnter={() => setPausado(true)}
      onMouseLeave={() => setPausado(false)}
      onFocus={() => setPausado(true)}
      onBlur={() => setPausado(false)}
    >
      {aoClicar ? (
        <button
          type="button"
          className={`${estilos.conteudo} ${estilos.clicavel}`}
          onClick={() => {
            aoClicar();
            aoSumir(id);
          }}
        >
          {conteudo}
        </button>
      ) : (
        <div className={estilos.conteudo}>{conteudo}</div>
      )}
      <IconButton
        className={estilos.fechar}
        tamanho="sm"
        rotulo="Fechar aviso"
        icone={X}
        onClick={() => aoSumir(id)}
      />
    </li>
  );
}

/**
 * A fila de avisos do app, no canto inferior direito, acima do botão do assistente (e da barra
 * inferior no celular), na camada mais alta da tela: nenhum painel, modal ou o assistente a cobre.
 */
export function ProvedorDeToasts({ children }: { children: ReactNode }) {
  const [fila, setFila] = useState<ToastNaFila[]>([]);
  const proximoId = useRef(0);

  const remover = useCallback((id: number) => {
    setFila((atual) => atual.filter((item) => item.id !== id));
  }, []);

  const valor = useMemo(
    () => ({
      mostrar: (toast: Toast) => {
        proximoId.current += 1;
        const id = proximoId.current;
        setFila((atual) => [...atual, { id, toast }].slice(-MAXIMO_DE_TOASTS));
      },
    }),
    [],
  );

  return (
    <ContextoDosToasts value={valor}>
      {children}
      <ol className={estilos.fila} aria-label="Avisos">
        {fila.map(({ id, toast }) => (
          <ItemDoToast key={id} id={id} toast={toast} aoSumir={remover} />
        ))}
      </ol>
    </ContextoDosToasts>
  );
}

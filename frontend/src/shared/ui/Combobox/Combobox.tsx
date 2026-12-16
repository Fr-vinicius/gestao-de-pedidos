import { type KeyboardEvent, type Ref, useEffect, useId, useState } from 'react';

import { Spinner } from '../Spinner/Spinner';
import estilos from './Combobox.module.css';

export interface OpcaoDoCombobox {
  id: string;
  rotulo: string;
  /** Segunda linha, em texto secundário: o que diferencia opções de mesmo nome. */
  detalhe?: string;
  /** Texto à direita do nome, como um preço. */
  lateral?: string;
}

/** Situação da lista: pronta, buscando na API ou com a busca falhando. */
export type SituacaoDaBusca =
  { tipo: 'pronta' } | { tipo: 'buscando' } | { tipo: 'erro'; mensagem: string };

interface ComboboxProps {
  rotulo: string;
  obrigatorio?: boolean;
  ajuda?: string;
  erro?: string;
  placeholder?: string;
  texto: string;
  aoMudarTexto: (texto: string) => void;
  aberto: boolean;
  aoMudarAberto: (aberto: boolean) => void;
  opcoes: readonly OpcaoDoCombobox[];
  /** Id da opção escolhida, marcada na lista. */
  escolhida?: string | null;
  aoEscolher: (opcao: OpcaoDoCombobox) => void;
  /** O que a lista diz quando a busca não encontra nada. */
  semResultado?: string;
  situacao?: SituacaoDaBusca;
  /** Chamado quando o campo perde o foco: o formulário marca o campo como visitado. */
  aoSair?: () => void;
  autoFocus?: boolean;
  ref?: Ref<HTMLInputElement>;
}

/**
 * Campo com lista e busca (padrão combobox da WAI-ARIA): digitar filtra, as setas andam pela lista,
 * Enter escolhe e Esc fecha sem escolher. O foco fica sempre no campo; a opção ativa é anunciada pelo
 * aria-activedescendant. Quem usa busca as opções e decide o que a escolha significa.
 */
export function Combobox({
  rotulo,
  obrigatorio = false,
  ajuda,
  erro,
  placeholder,
  texto,
  aoMudarTexto,
  aberto,
  aoMudarAberto,
  opcoes,
  escolhida = null,
  aoEscolher,
  semResultado = 'Nenhum resultado.',
  situacao = { tipo: 'pronta' },
  aoSair,
  autoFocus,
  ref,
}: ComboboxProps) {
  const id = useId();
  const idDaLista = `${id}-lista`;
  const idDaAjuda = `${id}-ajuda`;
  const idDoErro = `${id}-erro`;
  const [ativo, setAtivo] = useState(-1);
  const total = opcoes.length;
  const indiceAtivo = aberto && ativo < total ? ativo : -1;
  const idDaOpcao = (indice: number) => `${id}-opcao-${indice}`;

  useEffect(() => {
    if (indiceAtivo >= 0) {
      document.getElementById(`${id}-opcao-${indiceAtivo}`)?.scrollIntoView?.({ block: 'nearest' });
    }
  }, [id, indiceAtivo]);

  function escolher(indice: number) {
    const opcao = opcoes[indice];
    if (!opcao) {
      return;
    }
    aoEscolher(opcao);
    aoMudarAberto(false);
    setAtivo(-1);
  }

  function aoTeclar(evento: KeyboardEvent<HTMLInputElement>) {
    switch (evento.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        evento.preventDefault();
        if (!aberto) {
          aoMudarAberto(true);
          setAtivo(evento.key === 'ArrowDown' ? 0 : total - 1);
          return;
        }
        const passo = evento.key === 'ArrowDown' ? 1 : -1;
        setAtivo(total === 0 ? -1 : (indiceAtivo + passo + total) % total);
        return;
      }
      case 'Enter':
        if (aberto && indiceAtivo >= 0) {
          evento.preventDefault();
          escolher(indiceAtivo);
        }
        return;
      case 'Escape':
        if (aberto) {
          // Fecha só a lista: o diálogo em volta, se houver, continua aberto.
          evento.preventDefault();
          evento.stopPropagation();
          aoMudarAberto(false);
          setAtivo(-1);
        }
        return;
    }
  }

  const descricoes = [ajuda ? idDaAjuda : '', erro ? idDoErro : ''].filter(Boolean).join(' ');
  const listaVazia = situacao.tipo === 'pronta' && total === 0;

  return (
    <div className={estilos.campo}>
      <div className={estilos.rotulo}>
        <label htmlFor={id}>{rotulo}</label>
        {obrigatorio && (
          <span className={estilos.obrigatorio} aria-hidden="true">
            {' *'}
          </span>
        )}
      </div>
      <div className={estilos.caixa}>
        <input
          ref={ref}
          id={id}
          type="text"
          role="combobox"
          className={estilos.entrada}
          value={texto}
          placeholder={placeholder}
          autoComplete="off"
          autoFocus={autoFocus}
          maxLength={120}
          aria-autocomplete="list"
          aria-expanded={aberto}
          aria-controls={idDaLista}
          aria-activedescendant={indiceAtivo >= 0 ? idDaOpcao(indiceAtivo) : undefined}
          aria-required={obrigatorio || undefined}
          aria-invalid={erro ? true : undefined}
          aria-describedby={descricoes || undefined}
          onChange={(evento) => {
            aoMudarTexto(evento.target.value);
            aoMudarAberto(true);
            setAtivo(-1);
          }}
          onClick={() => aoMudarAberto(!aberto)}
          onKeyDown={aoTeclar}
          onBlur={() => {
            aoMudarAberto(false);
            setAtivo(-1);
            aoSair?.();
          }}
        />
        <div className={estilos.menu} hidden={!aberto}>
          <ul id={idDaLista} role="listbox" aria-label={rotulo} className={estilos.lista}>
            {opcoes.map((opcao, indice) => (
              <li
                key={opcao.id}
                id={idDaOpcao(indice)}
                role="option"
                aria-selected={opcao.id === escolhida}
                data-ativa={indice === indiceAtivo || undefined}
                className={estilos.opcao}
                // O mousedown tiraria o foco do campo e fecharia a lista antes do clique.
                onMouseDown={(evento) => evento.preventDefault()}
                onClick={() => escolher(indice)}
              >
                <span className={estilos.linha}>
                  <span className={estilos.nome}>{opcao.rotulo}</span>
                  {opcao.lateral && <span className={estilos.lateral}>{opcao.lateral}</span>}
                </span>
                {opcao.detalhe && <span className={estilos.detalhe}>{opcao.detalhe}</span>}
              </li>
            ))}
          </ul>
          {situacao.tipo === 'buscando' && (
            <p className={estilos.situacao} role="status">
              <Spinner comAtraso />
              Buscando…
            </p>
          )}
          {situacao.tipo === 'erro' && (
            <p className={`${estilos.situacao} ${estilos.falha}`} role="alert">
              {situacao.mensagem}
            </p>
          )}
          {listaVazia && (
            <p className={estilos.situacao} role="status">
              {semResultado}
            </p>
          )}
        </div>
      </div>
      {ajuda && (
        <p id={idDaAjuda} className={estilos.ajuda}>
          {ajuda}
        </p>
      )}
      {erro && (
        <p id={idDoErro} className={estilos.erro}>
          {erro}
        </p>
      )}
    </div>
  );
}

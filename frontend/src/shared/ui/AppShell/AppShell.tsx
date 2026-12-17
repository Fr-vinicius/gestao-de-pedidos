import { type LucideIcon, PanelLeftClose, PanelLeftOpen } from 'lucide-react';
import { type ReactNode, useId, useRef, useState } from 'react';
import { NavLink } from 'react-router';

import { useMediaQuery } from '@/shared/hooks/useMediaQuery';
import { guardarMenuRecolhido, menuRecolhidoGuardado } from '@/shared/lib/menu';

import { IconButton } from '../IconButton/IconButton';
import estilos from './AppShell.module.css';
import {
  type AcaoDeSair,
  AvatarDoUsuario,
  BotaoDeSair,
  CartaoDoUsuario,
  EscolhaDeTema,
  type IdentidadeDaMoldura,
} from './BlocosDaSessao';
import { PainelDaConta } from './PainelDaConta';

export type { AcaoDeSair, IdentidadeDaMoldura } from './BlocosDaSessao';

export interface ItemDeNavegacao {
  para: string;
  rotulo: string;
  icone: LucideIcon;
}

interface AppShellProps {
  marca: { nome: string; icone: LucideIcon };
  navegacao: readonly ItemDeNavegacao[];
  identidade: IdentidadeDaMoldura;
  /** Sem sair (a sessão ainda está sendo recuperada), o botão não aparece. */
  sair?: AcaoDeSair;
  children: ReactNode;
}

// As mesmas larguras do AppShell.module.css: abaixo de 768px a moldura é a do celular, e a partir
// de 1200px o menu começa aberto quando ninguém escolheu.
const CELULAR = '(max-width: 767px)';
const MENU_ABERTO = '(min-width: 1200px)';

function Marca({ nome, icone: Icone }: AppShellProps['marca']) {
  return (
    <span className={estilos.nomeDaMarca}>
      <span className={estilos.logo} aria-hidden="true">
        <Icone size={16} />
      </span>
      <span className={estilos.textoDaMarca}>{nome}</span>
    </span>
  );
}

/**
 * Moldura do app: menu lateral escuro e recolhível à esquerda e o painel de conteúdo, que ocupa o
 * resto da largura e é o único que rola. Não há barra no topo no desktop: o título fica uma vez só,
 * dentro da página. No celular, uma barra no alto com a marca e o botão da conta, e a navegação na
 * barra inferior. A moldura é escura nos dois temas: o data-theme="dark" em cada peça faz os tokens
 * dentro dela valerem o tema escuro.
 */
export function AppShell({ marca, navegacao, identidade, sair, children }: AppShellProps) {
  const celular = useMediaQuery(CELULAR);
  const larga = useMediaQuery(MENU_ABERTO);
  // A escolha de recolher fica guardada como o tema; antes de alguém escolher, a largura decide.
  const [escolhaDeRecolher, setEscolhaDeRecolher] = useState(menuRecolhidoGuardado);
  const recolhido = escolhaDeRecolher ?? !larga;
  const [contaAberta, setContaAberta] = useState(false);
  // O painel da conta só existe no celular; se a janela alargar, ele some com a barra que o abriu.
  const painelAberto = contaAberta && celular;
  const botaoDaConta = useRef<HTMLButtonElement>(null);
  const idDoMenu = useId();
  const idDoPainel = useId();

  function alternarMenu() {
    guardarMenuRecolhido(!recolhido);
    setEscolhaDeRecolher(!recolhido);
  }

  function fecharConta() {
    setContaAberta(false);
    botaoDaConta.current?.focus();
  }

  return (
    <div className={estilos.moldura} data-recolhido={recolhido || undefined}>
      <aside className={estilos.menu} data-theme="dark">
        <div className={estilos.marca}>
          <Marca {...marca} />
          <IconButton
            className={estilos.alternar}
            tamanho="sm"
            rotulo={recolhido ? 'Expandir menu' : 'Recolher menu'}
            icone={recolhido ? PanelLeftOpen : PanelLeftClose}
            aria-expanded={!recolhido}
            aria-controls={idDoMenu}
            onClick={alternarMenu}
          />
        </div>
        <nav id={idDoMenu} className={estilos.navegacao} aria-label="Menu principal">
          <ul className={estilos.lista}>
            {navegacao.map(({ para, rotulo, icone: Icone }) => (
              <li key={para}>
                <NavLink
                  to={para}
                  className={estilos.link}
                  title={recolhido && !celular ? rotulo : undefined}
                >
                  <Icone className={estilos.icone} size={18} strokeWidth={1.7} aria-hidden="true" />
                  <span className={estilos.rotulo}>{rotulo}</span>
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>
        <div className={estilos.pe}>
          <CartaoDoUsuario identidade={identidade} recolhido={recolhido} />
          <EscolhaDeTema recolhido={recolhido} />
          {sair && <BotaoDeSair {...sair} recolhido={recolhido} />}
        </div>
      </aside>

      {celular && (
        <header className={estilos.topo} data-theme="dark">
          <Marca {...marca} />
          <button
            ref={botaoDaConta}
            type="button"
            className={estilos.botaoDaConta}
            aria-label="Conta"
            aria-haspopup="dialog"
            aria-expanded={painelAberto}
            aria-controls={painelAberto ? idDoPainel : undefined}
            onClick={() => setContaAberta(true)}
          >
            <AvatarDoUsuario identidade={identidade} />
          </button>
        </header>
      )}

      <main className={estilos.painel}>
        <div className={estilos.conteudo}>{children}</div>
      </main>

      {painelAberto && (
        <PainelDaConta id={idDoPainel} titulo="Conta" aoFechar={fecharConta}>
          <CartaoDoUsuario identidade={identidade} recolhido={false} />
          <EscolhaDeTema recolhido={false} />
          {sair && (
            <BotaoDeSair
              saindo={sair.saindo}
              recolhido={false}
              aoSair={() => {
                // O painel fecha antes: se a saída falhar, o aviso aparece no conteúdo, à vista.
                fecharConta();
                sair.aoSair();
              }}
            />
          )}
        </PainelDaConta>
      )}
    </div>
  );
}

import { type LucideIcon, PanelLeftClose, PanelLeftOpen } from 'lucide-react';
import { type ReactNode, useId, useRef, useState } from 'react';
import { NavLink } from 'react-router';

import { useMediaQuery } from '@/shared/hooks/useMediaQuery';

import { IconButton } from '../IconButton/IconButton';
import estilos from './AppShell.module.css';
import {
  type AcaoDeSair,
  AvatarDoUsuario,
  BlocoDaConta,
  BotaoDeSair,
  CartaoDoUsuario,
  EscolhaDeTema,
  type IdentidadeDaMoldura,
} from './BlocosDaSessao';
import { LugarDaAcao } from './lugarDaAcao';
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
  /** O caminho da página atual na topbar, do mais geral ao mais específico. */
  caminho?: readonly string[];
  /** Sem sair (a sessão ainda está sendo recuperada), o botão não aparece. */
  sair?: AcaoDeSair;
  children: ReactNode;
}

// As mesmas larguras do AppShell.module.css: abaixo de 768px a moldura é a do celular, e a partir
// de 1200px o menu começa aberto.
const CELULAR = '(max-width: 767px)';
const MENU_ABERTO = '(min-width: 1200px)';

/**
 * Moldura do app: menu lateral e topbar escuros em volta do painel de conteúdo, que é o único que
 * rola. No celular, topbar no alto, barra inferior com a navegação e o painel da conta. A moldura é
 * escura nos dois temas: o data-theme="dark" em cada peça faz os tokens dentro dela valerem o tema
 * escuro, sem cor própria.
 */
export function AppShell({
  marca,
  navegacao,
  identidade,
  caminho = [],
  sair,
  children,
}: AppShellProps) {
  const celular = useMediaQuery(CELULAR);
  const larga = useMediaQuery(MENU_ABERTO);
  // A escolha de recolher vale enquanto a página estiver aberta; antes dela, a largura decide.
  const [escolhaDeRecolher, setEscolhaDeRecolher] = useState<boolean | null>(null);
  const recolhido = escolhaDeRecolher ?? !larga;
  const [contaAberta, setContaAberta] = useState(false);
  // O painel da conta só existe no celular; se a janela alargar, ele some com a barra que o abriu.
  const painelAberto = contaAberta && celular;
  const [lugarDaAcao, setLugarDaAcao] = useState<HTMLDivElement | null>(null);
  const botaoDaConta = useRef<HTMLButtonElement>(null);
  const idDoMenu = useId();
  const idDoPainel = useId();
  const IconeDaMarca = marca.icone;

  function fecharConta() {
    setContaAberta(false);
    botaoDaConta.current?.focus();
  }

  return (
    <LugarDaAcao value={lugarDaAcao}>
      <div className={estilos.moldura} data-recolhido={recolhido || undefined}>
        <aside className={estilos.menu} data-theme="dark">
          <div className={estilos.marca}>
            <span className={estilos.nomeDaMarca}>
              <IconeDaMarca className={estilos.iconeDaMarca} size={20} aria-hidden="true" />
              {marca.nome}
            </span>
            <IconButton
              rotulo={recolhido ? 'Expandir menu' : 'Recolher menu'}
              icone={recolhido ? PanelLeftOpen : PanelLeftClose}
              aria-expanded={!recolhido}
              aria-controls={idDoMenu}
              onClick={() => setEscolhaDeRecolher(!recolhido)}
            />
          </div>
          <div className={estilos.conta}>
            <BlocoDaConta identidade={identidade} recolhido={recolhido} />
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
                    <Icone className={estilos.icone} size={20} aria-hidden="true" />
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

        <header className={estilos.topo} data-theme="dark">
          <p className={estilos.caminho}>
            {caminho.map((parte, indice) => (
              <span key={parte} className={estilos.parteDoCaminho}>
                {indice > 0 && <span aria-hidden="true"> › </span>}
                {parte}
              </span>
            ))}
          </p>
          <div ref={setLugarDaAcao} className={estilos.acao} />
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

        <main className={estilos.painel}>
          <div className={estilos.conteudo}>{children}</div>
        </main>

        {painelAberto && (
          <PainelDaConta id={idDoPainel} titulo="Conta" aoFechar={fecharConta}>
            <BlocoDaConta identidade={identidade} recolhido={false} />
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
    </LugarDaAcao>
  );
}

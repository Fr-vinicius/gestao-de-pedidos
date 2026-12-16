import { LogOut, Moon, Sun, User } from 'lucide-react';

import { useTema } from '@/shared/hooks/useTema';
import type { Tema } from '@/shared/lib/tema';

import { Button } from '../Button/Button';
import { IconButton } from '../IconButton/IconButton';
import { type OpcaoDoSegmented, Segmented } from '../Segmented/Segmented';
import { Skeleton } from '../Skeleton/Skeleton';
import { ThemeToggle } from '../ThemeToggle/ThemeToggle';
import estilos from './BlocosDaSessao.module.css';

/** Quem está na sessão, como a moldura mostra: a conta, o nome e o e-mail de quem entrou. */
export type IdentidadeDaMoldura =
  | { estado: 'carregando' }
  | { estado: 'indisponivel' }
  | { estado: 'pronta'; conta: string; usuario: string; email: string };

export interface AcaoDeSair {
  aoSair: () => void;
  saindo: boolean;
}

interface BlocoProps {
  identidade: IdentidadeDaMoldura;
  /** Menu recolhido: só o quadrado ou o círculo aparece; o texto continua para o leitor de tela. */
  recolhido: boolean;
}

const OPCOES_DE_TEMA: readonly OpcaoDoSegmented<Tema>[] = [
  { valor: 'light', rotulo: 'Claro', icone: Sun },
  { valor: 'dark', rotulo: 'Escuro', icone: Moon },
];

/** "Loja da Maria" vira "LM" com duas letras e "L" com uma. */
function iniciais(nome: string, letras: 1 | 2): string {
  const palavras = nome.trim().split(/\s+/).filter(Boolean);
  const escolhidas =
    letras === 2 && palavras.length > 1 ? [palavras[0], palavras.at(-1)] : palavras;
  return escolhidas
    .slice(0, letras)
    .map((palavra) => Array.from(palavra ?? '')[0] ?? '')
    .join('')
    .toLocaleUpperCase('pt-BR');
}

function classes(...nomes: (string | false | undefined)[]): string {
  return nomes.filter(Boolean).join(' ');
}

export function BlocoDaConta({ identidade, recolhido }: BlocoProps) {
  if (identidade.estado === 'indisponivel') {
    return (
      <p className={recolhido ? 'visualmente-oculto' : estilos.indisponivel}>
        Dados da conta indisponíveis.
      </p>
    );
  }

  if (identidade.estado === 'carregando') {
    return (
      <div className={classes(estilos.conta, recolhido && estilos.recolhido)} aria-busy="true">
        <span className="visualmente-oculto">Carregando conta…</span>
        <span className={classes(estilos.iniciais, estilos.vazio)} aria-hidden="true" />
        {!recolhido && (
          <span className={estilos.textos}>
            <Skeleton largura="70%" />
            <Skeleton forma="legenda" largura="50%" />
          </span>
        )}
      </div>
    );
  }

  return (
    <div
      className={classes(estilos.conta, recolhido && estilos.recolhido)}
      title={recolhido ? identidade.conta : undefined}
    >
      <span className={estilos.iniciais} aria-hidden="true">
        {iniciais(identidade.conta, 2)}
      </span>
      <span className={recolhido ? 'visualmente-oculto' : estilos.textos}>
        <span className={estilos.nome} title={recolhido ? undefined : identidade.conta}>
          {identidade.conta}
        </span>
        <span className={estilos.detalhe} title={recolhido ? undefined : identidade.usuario}>
          {identidade.usuario}
        </span>
      </span>
    </div>
  );
}

export function AvatarDoUsuario({ identidade }: { identidade: IdentidadeDaMoldura }) {
  return (
    <span className={estilos.avatar} aria-hidden="true">
      {identidade.estado === 'pronta' ? iniciais(identidade.usuario, 1) : <User size={16} />}
    </span>
  );
}

export function CartaoDoUsuario({ identidade, recolhido }: BlocoProps) {
  if (identidade.estado !== 'pronta') {
    return null;
  }

  return (
    <div
      className={classes(estilos.usuario, recolhido && estilos.recolhido)}
      title={recolhido ? identidade.usuario : undefined}
    >
      <AvatarDoUsuario identidade={identidade} />
      <span className={recolhido ? 'visualmente-oculto' : estilos.textos}>
        <span className={estilos.nome} title={recolhido ? undefined : identidade.usuario}>
          {identidade.usuario}
        </span>
        <span className={estilos.detalhe} title={recolhido ? undefined : identidade.email}>
          {identidade.email}
        </span>
      </span>
    </div>
  );
}

/** A chave "Claro | Escuro"; no menu recolhido, o botão de ícone que alterna. */
export function EscolhaDeTema({ recolhido }: { recolhido: boolean }) {
  const { tema, escolher } = useTema();

  if (recolhido) {
    return <ThemeToggle />;
  }
  return <Segmented rotulo="Tema" opcoes={OPCOES_DE_TEMA} valor={tema} aoMudar={escolher} />;
}

export function BotaoDeSair({ aoSair, saindo, recolhido }: AcaoDeSair & { recolhido: boolean }) {
  if (recolhido) {
    return (
      <IconButton
        rotulo="Sair"
        icone={LogOut}
        disabled={saindo}
        aria-busy={saindo || undefined}
        onClick={aoSair}
      />
    );
  }
  return (
    <Button
      variante="ghost"
      icone={LogOut}
      carregando={saindo}
      className={estilos.sair}
      onClick={aoSair}
    >
      {saindo ? 'Saindo…' : 'Sair'}
    </Button>
  );
}

import { Outlet, useMatches } from 'react-router';

import { useSair, useUsuarioAtual } from '@/features/auth';
import { TempoRealDePedidos } from '@/features/pedidos';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { AppShell, type IdentidadeDaMoldura } from '@/shared/ui/AppShell/AppShell';

import estilos from './LayoutDoApp.module.css';
import { CAMINHOS, caminhoDasRotas, MARCA, NAVEGACAO } from './navegacao';

function identidadeDaSessao({
  data,
  isError,
}: ReturnType<typeof useUsuarioAtual>): IdentidadeDaMoldura {
  if (data) {
    return {
      estado: 'pronta',
      conta: data.conta.nome,
      usuario: data.usuario.nome,
      email: data.usuario.email,
    };
  }
  return { estado: isError ? 'indisponivel' : 'carregando' };
}

/**
 * Liga a sessão à moldura: quem está na conta, o caminho da página atual e a saída. Só existe com
 * sessão, então é aqui que o tempo real dos pedidos abre (e fecha ao sair).
 */
export function LayoutDoApp() {
  const sair = useSair();
  const usuarioAtual = useUsuarioAtual();
  const caminho = caminhoDasRotas(useMatches());

  return (
    <TempoRealDePedidos lista={CAMINHOS.pedidos}>
      <AppShell
        marca={MARCA}
        navegacao={NAVEGACAO}
        identidade={identidadeDaSessao(usuarioAtual)}
        caminho={caminho}
        sair={{ aoSair: () => sair.mutate(), saindo: sair.isPending }}
      >
        {sair.isError && (
          <div className={estilos.aviso}>
            <Alert tom="danger">{textoDoErro(sair.error)}</Alert>
          </div>
        )}
        <Outlet />
      </AppShell>
    </TempoRealDePedidos>
  );
}

import { Outlet } from 'react-router';

import { Assistente } from '@/features/analises';
import { useSair, useUsuarioAtual } from '@/features/auth';
import { TempoRealDePedidos } from '@/features/pedidos';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { AppShell, type IdentidadeDaMoldura } from '@/shared/ui/AppShell/AppShell';

import estilos from './LayoutDoApp.module.css';
import { CAMINHOS, MARCA, NAVEGACAO } from './navegacao';

function identidadeDaSessao({
  data,
  isError,
}: ReturnType<typeof useUsuarioAtual>): IdentidadeDaMoldura {
  if (data) {
    return {
      estado: 'pronta',
      usuario: data.usuario.nome,
      email: data.usuario.email,
    };
  }
  return { estado: isError ? 'indisponivel' : 'carregando' };
}

/**
 * Liga a sessão à moldura: quem está na conta e a saída. Só existe com sessão, então é aqui que o
 * tempo real dos pedidos abre (e fecha ao sair) e que o assistente aparece, em todas as telas.
 */
export function LayoutDoApp() {
  const sair = useSair();
  const usuarioAtual = useUsuarioAtual();

  return (
    <TempoRealDePedidos lista={CAMINHOS.pedidos}>
      <AppShell
        marca={MARCA}
        navegacao={NAVEGACAO}
        identidade={identidadeDaSessao(usuarioAtual)}
        sair={{ aoSair: () => sair.mutate(), saindo: sair.isPending }}
      >
        {sair.isError && (
          <div className={estilos.aviso}>
            <Alert tom="danger">{textoDoErro(sair.error)}</Alert>
          </div>
        )}
        <Outlet />
      </AppShell>
      <Assistente />
    </TempoRealDePedidos>
  );
}

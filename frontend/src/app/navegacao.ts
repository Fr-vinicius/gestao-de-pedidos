import { ClipboardList, MessageSquareText, Package, Users } from 'lucide-react';

import type { ItemDeNavegacao } from '@/shared/ui/AppShell/AppShell';

export const CAMINHOS = {
  entrada: '/entrar',
  cadastro: '/cadastro',
  pedidos: '/pedidos',
  clientes: '/clientes',
  produtos: '/produtos',
  perguntas: '/perguntas',
} as const;

export const MARCA = { nome: 'Gestão de Pedidos', icone: Package };

export const NAVEGACAO: readonly ItemDeNavegacao[] = [
  { para: CAMINHOS.pedidos, rotulo: 'Pedidos', icone: ClipboardList },
  { para: CAMINHOS.clientes, rotulo: 'Clientes', icone: Users },
  { para: CAMINHOS.produtos, rotulo: 'Produtos', icone: Package },
  { para: CAMINHOS.perguntas, rotulo: 'Perguntas', icone: MessageSquareText },
];

/** O que cada rota declara no `handle`: o título dela no caminho da topbar. */
export interface HandleDaRota {
  titulo: string;
}

/**
 * O caminho da topbar sai das rotas que casam com o endereço, da mais geral à mais específica:
 * uma rota filha de /pedidos com o título "Novo pedido" vira "Pedidos › Novo pedido".
 */
export function caminhoDasRotas(rotas: readonly { handle: unknown }[]): string[] {
  return rotas.flatMap(({ handle }) => {
    const titulo: unknown = (handle as Partial<HandleDaRota> | undefined)?.titulo;
    return typeof titulo === 'string' ? [titulo] : [];
  });
}

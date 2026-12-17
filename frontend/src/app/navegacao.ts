import { Package, ShoppingBag, Users } from 'lucide-react';

import type { ItemDeNavegacao } from '@/shared/ui/AppShell/AppShell';

export const CAMINHOS = {
  entrada: '/entrar',
  cadastro: '/cadastro',
  pedidos: '/pedidos',
  clientes: '/clientes',
  produtos: '/produtos',
} as const;

export const MARCA = { nome: 'Pedidos', icone: ShoppingBag };

export const NAVEGACAO: readonly ItemDeNavegacao[] = [
  { para: CAMINHOS.pedidos, rotulo: 'Pedidos', icone: ShoppingBag },
  { para: CAMINHOS.clientes, rotulo: 'Clientes', icone: Users },
  { para: CAMINHOS.produtos, rotulo: 'Produtos', icone: Package },
];

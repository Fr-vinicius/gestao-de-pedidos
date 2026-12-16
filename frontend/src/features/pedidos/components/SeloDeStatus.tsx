import { Badge } from '@/shared/ui/Badge/Badge';

import { type StatusDoPedido, TOM_DO_STATUS } from '../model/pedido';

/** O status escrito, no tom dele. Processando pulsa enquanto o worker trabalha. */
export function SeloDeStatus({ status }: { status: StatusDoPedido }) {
  return (
    <Badge tom={TOM_DO_STATUS[status]} ponto pulsando={status === 'Processando'}>
      {status}
    </Badge>
  );
}

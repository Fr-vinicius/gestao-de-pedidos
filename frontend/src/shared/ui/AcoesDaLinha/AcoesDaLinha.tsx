import { Pencil, Trash2 } from 'lucide-react';

import { IconButton } from '../IconButton/IconButton';
import estilos from './AcoesDaLinha.module.css';

interface AcoesDaLinhaProps {
  /** O nome do item da linha: entra no nome acessível de cada botão ("Editar Maria Souza"). */
  nome: string;
  aoEditar: () => void;
  aoExcluir: () => void;
}

/** Editar e Excluir no fim da linha de uma tabela de cadastros, como botões de ícone. */
export function AcoesDaLinha({ nome, aoEditar, aoExcluir }: AcoesDaLinhaProps) {
  return (
    <div className={estilos.acoes}>
      <IconButton rotulo={`Editar ${nome}`} icone={Pencil} onClick={aoEditar} />
      <IconButton
        rotulo={`Excluir ${nome}`}
        icone={Trash2}
        className={estilos.excluir}
        onClick={aoExcluir}
      />
    </div>
  );
}

import { Eye, EyeOff } from 'lucide-react';
import { type InputHTMLAttributes, type Ref, useId, useState } from 'react';

import { IconButton } from '../IconButton/IconButton';
import estilos from './TextField.module.css';

interface TextFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'required'> {
  rotulo: string;
  ajuda?: string;
  /** Mensagem de erro do campo. Quem usa decide quando mostrar (depois de sair do campo ou de enviar). */
  erro?: string;
  obrigatorio?: boolean;
  ref?: Ref<HTMLInputElement>;
}

export function TextField({
  rotulo,
  ajuda,
  erro,
  obrigatorio = false,
  type = 'text',
  id,
  className,
  ...props
}: TextFieldProps) {
  const idGerado = useId();
  const idDoCampo = id ?? idGerado;
  const idDaAjuda = `${idDoCampo}-ajuda`;
  const idDoErro = `${idDoCampo}-erro`;
  const [senhaVisivel, setSenhaVisivel] = useState(false);
  const ehSenha = type === 'password';

  const descricoes = [ajuda ? idDaAjuda : '', erro ? idDoErro : ''].filter(Boolean).join(' ');

  return (
    <div className={[estilos.campo, className ?? ''].filter(Boolean).join(' ')}>
      {/* O asterisco fica fora do <label>: o nome do campo é só o rótulo, e o obrigatório vai no aria-required. */}
      <div className={estilos.rotulo}>
        <label htmlFor={idDoCampo}>{rotulo}</label>
        {obrigatorio && (
          <span className={estilos.obrigatorio} aria-hidden="true">
            {' *'}
          </span>
        )}
      </div>
      <div className={estilos.caixa}>
        <input
          {...props}
          id={idDoCampo}
          type={ehSenha && senhaVisivel ? 'text' : type}
          className={[estilos.entrada, ehSenha ? estilos.comBotao : ''].filter(Boolean).join(' ')}
          aria-required={obrigatorio || undefined}
          aria-invalid={erro ? true : undefined}
          aria-describedby={descricoes || undefined}
        />
        {ehSenha && (
          <IconButton
            className={estilos.botaoDaSenha}
            tamanho="sm"
            rotulo={senhaVisivel ? 'Ocultar senha' : 'Mostrar senha'}
            icone={senhaVisivel ? EyeOff : Eye}
            aria-controls={idDoCampo}
            onClick={() => setSenhaVisivel((visivel) => !visivel)}
          />
        )}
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

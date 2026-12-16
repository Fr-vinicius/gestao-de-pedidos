import { useEffect, useState } from 'react';

/** A hora atual, renovada a cada `intervaloMs`: mantém "há 3 min" em dia sem recarregar a lista. */
export function useAgora(intervaloMs = 30_000): Date {
  const [agora, setAgora] = useState(() => new Date());

  useEffect(() => {
    const relogio = setInterval(() => setAgora(new Date()), intervaloMs);
    return () => clearInterval(relogio);
  }, [intervaloMs]);

  return agora;
}

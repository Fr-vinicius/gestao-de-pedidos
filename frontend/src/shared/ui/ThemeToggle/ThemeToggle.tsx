import { Moon, Sun } from 'lucide-react';

import { useTema } from '@/shared/hooks/useTema';

import { IconButton } from '../IconButton/IconButton';

export function ThemeToggle() {
  const { tema, alternar } = useTema();
  const escuro = tema === 'dark';

  return (
    <IconButton
      rotulo={escuro ? 'Usar tema claro' : 'Usar tema escuro'}
      icone={escuro ? Sun : Moon}
      onClick={alternar}
    />
  );
}

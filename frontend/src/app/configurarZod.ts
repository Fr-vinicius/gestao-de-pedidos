import { z } from 'zod';

// A CSP do Nginx não libera eval. Sem isto, o Zod testa `new Function` ao montar cada esquema de
// objeto e o navegador registra uma violação da CSP; o custo é validar sem o atalho compilado,
// irrelevante neste volume. Precisa rodar antes de qualquer esquema existir: o main.tsx importa
// este módulo antes do App.
z.config({ jitless: true });

/** Chave do header Idempotency-Key: um UUID por formulário aberto, reaproveitado em todo reenvio. */
export function gerarChaveDeIdempotencia(): string {
  return crypto.randomUUID();
}

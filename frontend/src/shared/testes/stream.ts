import { HttpResponse } from 'msw';

const codificador = new TextEncoder();

/**
 * Resposta de Server-Sent Events que o teste controla: abre com 200 e fica aberta até o teste
 * fechar, entregando o texto que o teste enviar, como o servidor faria.
 */
export function streamDeTeste() {
  let controlador: ReadableStreamDefaultController<Uint8Array> | null = null;
  let fechado = false;
  const corpo = new ReadableStream<Uint8Array>({
    start(c) {
      controlador = c;
      // O MSW só entrega a resposta com o primeiro pedaço do corpo; o servidor de verdade manda os
      // headers na hora. Um comentário, que o leitor ignora, faz o papel desse envio imediato.
      c.enqueue(codificador.encode(': aberto\n\n'));
    },
    cancel() {
      fechado = true;
    },
  });

  return {
    resposta: () =>
      new HttpResponse(corpo, {
        status: 200,
        headers: { 'Content-Type': 'text/event-stream', 'Cache-Control': 'no-cache, no-store' },
      }),
    /** Texto cru do protocolo: `event: status\ndata: {...}\n\n`. */
    enviar(texto: string) {
      if (!fechado) {
        controlador?.enqueue(codificador.encode(texto));
      }
    },
    fechar() {
      if (!fechado) {
        fechado = true;
        controlador?.close();
      }
    },
  };
}

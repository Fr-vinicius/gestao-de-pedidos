import {
  argumentosEmTexto,
  nomeDaConsulta,
  type RespostaDaPergunta,
  trechosDaResposta,
} from '../model/pergunta';
import estilos from './PaginaDePerguntas.module.css';

interface RespostaComConsultasProps {
  resposta: RespostaDaPergunta;
}

/** O texto com os números destacados e, recolhidas, as consultas que deram cada número, para conferir. */
export function RespostaComConsultas({ resposta }: RespostaComConsultasProps) {
  return (
    <section className={estilos.cartao} aria-labelledby="resposta-da-pergunta">
      <div className={estilos.resposta}>
        <h2 id="resposta-da-pergunta" className={estilos.tituloDoCartao}>
          Resposta
        </h2>
        <p className={estilos.texto}>
          {trechosDaResposta(resposta.texto).map((trecho, indice) =>
            trecho.numero ? (
              <strong key={indice} className={estilos.numero}>
                {trecho.texto}
              </strong>
            ) : (
              trecho.texto
            ),
          )}
        </p>
      </div>

      {resposta.consultas.length > 0 && (
        <details className={estilos.consultas}>
          <summary className={estilos.resumo}>
            Consultas usadas ({resposta.consultas.length})
          </summary>
          <ol className={estilos.listaDeConsultas}>
            {resposta.consultas.map((consulta, indice) => (
              <li key={indice} className={estilos.consulta}>
                <p className={estilos.nomeDaConsulta}>{nomeDaConsulta(consulta.ferramenta)}</p>
                <p className={estilos.argumentos}>{argumentosEmTexto(consulta.argumentos)}</p>
                <pre className={estilos.resultado}>
                  {JSON.stringify(consulta.resultado, null, 2)}
                </pre>
              </li>
            ))}
          </ol>
        </details>
      )}
    </section>
  );
}

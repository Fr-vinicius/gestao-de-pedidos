import {
  argumentosEmTexto,
  nomeDaConsulta,
  type RespostaDaPergunta,
  trechosDaResposta,
} from '../model/pergunta';
import estilos from './Conversa.module.css';

interface RespostaComConsultasProps {
  resposta: RespostaDaPergunta;
}

/**
 * O balão da resposta: o texto com os números destacados e, embaixo, as consultas que deram cada
 * número. Recolhidas, elas são uma linha; abertas, mostram argumentos e resultado, para conferir.
 */
export function RespostaComConsultas({ resposta }: RespostaComConsultasProps) {
  const nomes = [
    ...new Set(resposta.consultas.map((consulta) => nomeDaConsulta(consulta.ferramenta))),
  ];

  return (
    <div className={`${estilos.balao} ${estilos.doAssistente}`}>
      <p>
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

      {resposta.consultas.length > 0 && (
        <details className={estilos.consultas}>
          <summary className={estilos.resumo}>Consultas: {nomes.join(', ')}</summary>
          <ol className={estilos.listaDeConsultas}>
            {resposta.consultas.map((consulta, indice) => (
              <li key={indice} className={estilos.consulta}>
                <p className={estilos.nomeDaConsulta}>{nomeDaConsulta(consulta.ferramenta)}</p>
                <p>{argumentosEmTexto(consulta.argumentos)}</p>
                <pre className={estilos.resultado}>
                  {JSON.stringify(consulta.resultado, null, 2)}
                </pre>
              </li>
            ))}
          </ol>
        </details>
      )}
    </div>
  );
}

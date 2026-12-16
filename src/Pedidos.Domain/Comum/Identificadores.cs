namespace Pedidos.Domain.Comum;

// Ids tipados: o compilador impede passar o id de um cliente onde se espera o de um produto.
// Ficam no núcleo compartilhado porque os contextos se referenciam só por id.
// O valor é um UUID v7, gerado fora do domínio para os testes controlarem.

public readonly record struct ContaId(Guid Valor)
{
    public override string ToString() => Valor.ToString();
}

public readonly record struct UsuarioId(Guid Valor)
{
    public override string ToString() => Valor.ToString();
}

public readonly record struct ClienteId(Guid Valor)
{
    public override string ToString() => Valor.ToString();
}

public readonly record struct ProdutoId(Guid Valor)
{
    public override string ToString() => Valor.ToString();
}

public readonly record struct PedidoId(Guid Valor)
{
    public override string ToString() => Valor.ToString();
}

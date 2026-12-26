// A1. Modele o JSON em classes ou records (quantas classes são necessárias? quais campos podem ser null?).
using System.Text.Json.Serialization;

public enum StatusPedido { Pendente, Entregue, Cancelado };

public record Endereco(string Cidade, string uf, string cep);
public record Cliente(int Id, string Nome, string? Email, Endereco Endereco);
public record Item(string Sku, string Descricao, int Quantidade, decimal PrecoUnitario);

// string? resolve esse caso
// A4. Confirme que o pedido sem o campo cupom carrega sem erro.
public record Pedido(int Id, StatusPedido Status, DateTime Data, Cliente Cliente,
                     List<Item> Itens, string? Cupom, decimal Frete)
{
    [JsonIgnore]
    public decimal ValorTotal => Itens.Sum(item => (item.Quantidade * item.PrecoUnitario)) + Frete;
}
public record Relatorio(string Loja, DateTime GeradoEm, List<Pedido> Pedidos);
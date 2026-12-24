using System.Text.Json;
using System.Text.Json.Serialization;

// A2.Leia o arquivo e desserialize. Se alguma propriedade vier vazia, investigue o motivo (pista: maiúsculas / minúsculas e JsonSerializerOptions).
string caminho = Path.Combine(AppContext.BaseDirectory, "pedidos.json");
string texto_json = File.ReadAllText(caminho);

var opcoes = new JsonSerializerOptions {
    PropertyNameCaseInsensitive = true,
    Converters = { new JsonStringEnumConverter() }
};
Relatorio? relatorio = JsonSerializer.Deserialize<Relatorio>(texto_json, opcoes);

Console.WriteLine(relatorio?.Loja);
Console.WriteLine(relatorio?.GeradoEm);
Console.WriteLine(relatorio?.Pedidos);
Console.ReadLine();


/*
Coloquei as definições após pq nesse tipo de arquivo o C# exige 
que as instruções venham primeiro e depois as declarações das variáveis
*/

// A1. Modele o JSON em classes ou records (quantas classes são necessárias? quais campos podem ser null?).
public enum StatusPedido { Pendente, Entregue, Cancelado};

public record Endereco(string Cidade, string uf, string cep);
public record Cliente(int Id, string Nome, string? Email, Endereco Endereco);
public record Item(string Sku, string Descricao, int Quantidade, decimal PrecoUnitario);
public record Pedido(int Id, StatusPedido Status, DateTime Data, Cliente Cliente, 
                    List<Item> Itens, string Cupom, decimal Frete);
public record Relatorio(string Loja, DateTime GeradoEm, List<Pedido> Pedidos);


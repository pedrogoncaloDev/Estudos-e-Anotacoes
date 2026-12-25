using System.Text.Json;
using System.Text.Json.Serialization;

// A2.Leia o arquivo e desserialize. Se alguma propriedade vier vazia,
// investigue o motivo (pista: maiúsculas / minúsculas e JsonSerializerOptions).
string caminho = Path.Combine(AppContext.BaseDirectory, "pedidos.json");
string texto_json = File.ReadAllText(caminho);

// A3. Faça o status virar um enum mesmo estando em minúsculas no JSON
// (pista: JsonStringEnumConverter; veja a seção 7 da DOCUMENTACAO.md).
var opcoes = new JsonSerializerOptions {
    PropertyNameCaseInsensitive = true,
    Converters = { new JsonStringEnumConverter() }
};

try
{
    Relatorio? relatorio = JsonSerializer.Deserialize<Relatorio>(texto_json, opcoes);
    Console.WriteLine("Loja: " + relatorio?.Loja);
    Console.WriteLine("Gerado em: " + relatorio?.GeradoEm);
    Console.WriteLine("Pedidos: " + JsonSerializer.Serialize(relatorio?.Pedidos));
    Console.ReadLine();
}
catch (JsonException error)
{
    // A5. Quebre o JSON de propósito (apague uma vírgula) e imprima uma mensagem de erro com linha e posição (pista: JsonException).
    Console.WriteLine($"Json inválido em {error.Path}, linha {error.LineNumber + 1}: {error.Message}");
    Console.ReadLine();
    return;
}

/*
Coloquei as definições após pq nesse tipo de arquivo o C# exige 
que as instruções venham primeiro e depois as declarações das variáveis
*/

// A1. Modele o JSON em classes ou records (quantas classes são necessárias? quais campos podem ser null?).
public enum StatusPedido { Pendente, Entregue, Cancelado};

public record Endereco(string Cidade, string uf, string cep);
public record Cliente(int Id, string Nome, string? Email, Endereco Endereco);
public record Item(string Sku, string Descricao, int Quantidade, decimal PrecoUnitario);

// string? resolve esse caso
// A4. Confirme que o pedido sem o campo cupom carrega sem erro.
public record Pedido(int Id, StatusPedido Status, DateTime Data, Cliente Cliente,
                     List<Item> Itens, string? Cupom, decimal Frete);
public record Relatorio(string Loja, DateTime GeradoEm, List<Pedido> Pedidos);


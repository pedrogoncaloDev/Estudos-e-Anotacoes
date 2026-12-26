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

    // Mostra todos os pedidos
    Console.WriteLine("Pedidos: " + JsonSerializer.Serialize(relatorio?.Pedidos));

    if (relatorio is not null)
    {
        ExerciciosB.B1_ListarEntregues(relatorio);
        ExerciciosB.B2_ValorTotalCadaPedido(relatorio);
        ExerciciosB.B3_faturamentoTotalSemCancelados(relatorio);
        ExerciciosB.B4_QuantoCadaClienteGastou(relatorio);
        ExerciciosB.B5_ItemMaisVendido(relatorio);
        ExerciciosB.B6_FaturamentoUF(relatorio);
    }

    Console.ReadLine();
}
catch (JsonException error)
{
    // A5. Quebre o JSON de propósito (apague uma vírgula) e
    // imprima uma mensagem de erro com linha e posição (pista: JsonException).
    Console.WriteLine($"Json inválido em {error.Path}, linha {error.LineNumber + 1}: {error.Message}");
    Console.ReadLine();
    return;
}
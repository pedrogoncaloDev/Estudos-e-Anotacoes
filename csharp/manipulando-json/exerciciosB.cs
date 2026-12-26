using System.Text.Json;

public static class ExerciciosB
{
    // B1. Liste só os pedidos entregues.
    public static void B1_ListarEntregues(Relatorio relatorio)
    {
        var pedidosEntregues = relatorio.Pedidos.Where(pedido => pedido.Status == StatusPedido.Entregue);

        Console.WriteLine("\n--- B1: Pedidos entregues ---");

        foreach (var pedido in pedidosEntregues)
        {
            Console.WriteLine(JsonSerializer.Serialize(pedido));
        }
    }

    // B2. Calcule o total de cada pedido. Por propriedade calculada da classe
    public static void B2_ValorTotalCadaPedido(Relatorio relatorio)
    {
        Console.WriteLine("\n--- B2: Valor Total de Cada Pedido ---");

        foreach (var pedido in relatorio.Pedidos)
        {
            Console.WriteLine(pedido?.ValorTotal);
        }
    }

    // B3. Calcule o faturamento total ignorando os cancelados.
    public static void B3_faturamentoTotalSemCancelados(Relatorio relatorio)
    {
        var pedidosQueNaoForamCancelados = relatorio.Pedidos.Where(pedido => pedido.Status != StatusPedido.Cancelado);
        decimal faturamentoTotal = 0;

        foreach (var pedido in pedidosQueNaoForamCancelados)
        {
            faturamentoTotal += pedido.ValorTotal;
        }

        Console.WriteLine("\n--- B3: Faturamento total ignorando os cancelados ---");
        Console.WriteLine(faturamentoTotal);
    }

    // B4. Mostre quanto cada cliente gastou (pista: GroupBy por Cliente.Id).
    public static void B4_QuantoCadaClienteGastou(Relatorio relatorio)
    {
        var GastoClientes = relatorio?.Pedidos.GroupBy(pedidos => pedidos.Cliente);

        Console.WriteLine("\n--- B4: Gasto de cada cliente ---");

        foreach (var pedido in GastoClientes ?? [])
        {
            Console.WriteLine($"Cliente: {pedido.Key.Nome}\nTotal gasto: {pedido.Sum(item => (item.ValorTotal))}\n");
        }
    }

    // B5. Descubra o item mais vendido por quantidade total (pista: SelectMany para "achatar" os itens de todos os pedidos).
    public static void B5_ItemMaisVendido(Relatorio relatorio)
    {
        var itens = relatorio?.Pedidos
                    .SelectMany(p => p.Itens)
                    .GroupBy(item => item.Sku)
                    .Select(grupo => new { Sku = grupo.Key, Nome = grupo.First().Descricao,Total = grupo.Sum(item => item.Quantidade)})
                    .OrderByDescending(linha => linha.Total)
                    .First();

        Console.WriteLine("\n--- B5: Item mais vendido por quantidade total ---");
        Console.WriteLine(itens);
    }

    // B6. Faturamento por UF, em ordem decrescente.
    public static void B6_FaturamentoUF(Relatorio relatorio)
    {
        var faturamentoPorUf = relatorio?.Pedidos?
                    .GroupBy(x => x.Cliente.Endereco.uf)
                    .Select(grupo => new { Uf = grupo.Key, Total = grupo.Sum(pedido => pedido.ValorTotal) })
                    .OrderByDescending(linha => linha.Total);

        Console.WriteLine("\n--- B6: Faturamento por UF, em ordem decrescente ---");
        Console.WriteLine(JsonSerializer.Serialize(faturamentoPorUf));
    }
}

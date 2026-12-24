# Tarefas: manipulação de JSON com `pedidos.json`

Marque cada item trocando `[ ]` por `[x]` quando concluir.

## A. Carregar
- [X] **A1.** Modele o JSON em classes ou `record`s (quantas classes são necessárias? quais campos podem ser `null`?).
- [ ] **A2.** Leia o arquivo e desserialize. Se alguma propriedade vier vazia, investigue o motivo (pista: maiúsculas/minúsculas e `JsonSerializerOptions`).
- [ ] **A3.** Faça o `status` virar um `enum` mesmo estando em minúsculas no JSON (pista: `JsonStringEnumConverter`; veja a seção 7 da `DOCUMENTACAO.md`).
- [ ] **A4.** Confirme que o pedido sem o campo `cupom` carrega sem erro.
- [ ] **A5.** Quebre o JSON de propósito (apague uma vírgula) e imprima uma mensagem de erro com linha e posição (pista: `JsonException`).

## B. Consultar (LINQ)
- [ ] **B1.** Liste só os pedidos entregues.
- [ ] **B2.** Calcule o total de cada pedido. Decida onde o cálculo deve ficar: em um método ou em uma propriedade calculada da classe?
- [ ] **B3.** Calcule o faturamento total ignorando os cancelados.
- [ ] **B4.** Mostre quanto cada cliente gastou (pista: `GroupBy` por `Cliente.Id`).
- [ ] **B5.** Descubra o item mais vendido por quantidade total (pista: `SelectMany` para "achatar" os itens de todos os pedidos).
- [ ] **B6.** Faturamento por UF, em ordem decrescente.

## C. Gerar um novo JSON
- [ ] **C1.** Crie um resumo por cliente com `nome`, `qtdPedidos` e `totalGasto`, e grave-o em um arquivo indentado (pista: tipos anônimos ou um novo `record`).
- [ ] **C2.** Omita do arquivo gerado os campos que forem `null` (pista: `DefaultIgnoreCondition`).
- [ ] **C3.** Use `[JsonPropertyName]` para que, no JSON de saída, o `totalGasto` se chame `total_gasto`.
- [ ] **C4.** Aplique o cupom `NATAL10` (10% sobre os itens, sem o frete) nos pedidos que o tiverem e grave o `totalComDesconto`. Pense em como tratar o pedido sem cupom.

## D. Sem classes (`JsonNode`)
- [ ] **D1.** Leia o arquivo como `JsonNode` e imprima a cidade do cliente do primeiro pedido.
- [ ] **D2.** Adicione `"prioridade": "alta"` em todos os pedidos pendentes e salve o resultado em um arquivo novo.
- [ ] **D3.** Remova o `email` de todos os clientes (anonimização).
- [ ] **D4.** Renomeie `precoUnitario` para `preco` em todos os itens. Não existe um "rename" pronto, então pense nos passos de ler, criar e remover.
- [ ] **D5.** Adicione um novo pedido ao array, construído com `JsonObject`.

## E. Somente leitura (`JsonDocument`)
- [ ] **E1.** Some todas as `quantidade` de todos os itens sem desserializar nada.
- [ ] **E2.** Liste os pedidos que têm o campo `cupom` com valor não nulo. Atenção à diferença entre "campo ausente" e "campo com valor `null`" (pista: `TryGetProperty` e `ValueKind`).

## F. Avançado
- [ ] **F1.** Escreva um `JsonConverter<decimal>` que aceite `25.5` e também `"25,50"`.
- [ ] **F2.** Converta o campo `data` para o horário de Brasília na saída (pista: `TimeZoneInfo`; no Windows o id é `"E. South America Standard Time"`, em Linux/macOS é `"America/Sao_Paulo"`).
- [ ] **F3.** Compare dois arquivos de pedidos e liste o que mudou.
- [ ] **F4.** Refaça C1 com `Newtonsoft.Json` e anote as diferenças de API.

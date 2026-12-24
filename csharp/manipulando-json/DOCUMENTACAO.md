# Documentação: manipulação de JSON no .NET

Guia de consulta para o projeto `manipulando-json` (alvo `net10.0`). Cada seção responde a quatro perguntas: **o que é**, **quando usar**, **como usar** e **cuidados**.

Os exemplos usam outro domínio (playlists de música) de propósito: servem para entender o conceito, e a aplicação ao `pedidos.json` fica por sua conta (veja o [mapa tarefas → ferramentas](#17-mapa-tarefas--ferramentas)).

Exemplos base usados ao longo do documento:

```csharp
public record Musica(string Titulo, int DuracaoSegundos, string? Letra);
public record Playlist(string Nome, List<Musica> Musicas);
```

## Índice

1. [Visão geral: qual ferramenta usar](#1-visão-geral-qual-ferramenta-usar)
2. [Setup: usings e pacotes](#2-setup-usings-e-pacotes)
3. [Arquivos e caminhos](#3-arquivos-e-caminhos)
4. [JsonSerializer](#4-jsonserializer)
5. [JsonSerializerOptions](#5-jsonserializeroptions)
6. [Atributos](#6-atributos)
7. [Enums](#7-enums)
8. [Datas, números e cultura](#8-datas-números-e-cultura)
9. [JsonConverter personalizado](#9-jsonconverter-personalizado)
10. [JsonNode (JSON dinâmico e editável)](#10-jsonnode-json-dinâmico-e-editável)
11. [JsonDocument e JsonElement (leitura rápida)](#11-jsondocument-e-jsonelement-leitura-rápida)
12. [Utf8JsonReader e Utf8JsonWriter (baixo nível)](#12-utf8jsonreader-e-utf8jsonwriter-baixo-nível)
13. [Erros e exceções](#13-erros-e-exceções)
14. [LINQ](#14-linq)
15. [Recursos de C# usados no projeto](#15-recursos-de-c-usados-no-projeto)
16. [Newtonsoft.Json (comparação)](#16-newtonsoftjson-comparação)
17. [Mapa tarefas → ferramentas](#17-mapa-tarefas--ferramentas)
18. [Referências](#18-referências)

---

## 1. Visão geral: qual ferramenta usar

O `System.Text.Json` já vem com o .NET. Ele oferece quatro formas de trabalhar, e a escolha depende do que você quer fazer.

| Quero... | Use | Característica | Seção |
|---|---|---|---|
| Trabalhar com objetos C# tipados (caso mais comum) | `JsonSerializer` | JSON ↔ classes/records | [4](#4-jsonserializer) |
| Editar o JSON sem criar classes | `JsonNode` | Mutável, parece dicionário/lista | [10](#10-jsonnode-json-dinâmico-e-editável) |
| Só consultar, rápido e sem alterar | `JsonDocument` | Somente leitura, mais leve | [11](#11-jsondocument-e-jsonelement-leitura-rápida) |
| Ler arquivo enorme sem carregar tudo | `Utf8JsonReader` | Streaming, token a token | [12](#12-utf8jsonreader-e-utf8jsonwriter-baixo-nível) |

**Regra prática:** comece com `JsonSerializer`. Use `JsonNode` quando a estrutura for desconhecida ou você só quiser mexer em um pedaço. Os outros dois são para casos específicos.

Depois de desserializar, os dados são objetos C# comuns e você os consulta com [LINQ](#14-linq).

---

## 2. Setup: usings e pacotes

| Namespace | O que traz |
|---|---|
| `System.Text.Json` | `JsonSerializer`, `JsonSerializerOptions`, `JsonDocument`, `JsonElement`, `JsonException`, `Utf8JsonReader`, `Utf8JsonWriter`, `JsonNamingPolicy` |
| `System.Text.Json.Serialization` | Atributos (`JsonPropertyName`, `JsonIgnore`...), `JsonConverter`, `JsonStringEnumConverter`, `JsonIgnoreCondition` |
| `System.Text.Json.Nodes` | `JsonNode`, `JsonObject`, `JsonArray`, `JsonValue` |
| `System.Linq` | Operadores LINQ (já incluso por `ImplicitUsings` no seu `.csproj`) |
| `System.Globalization` | `CultureInfo`, para formatar números e datas na saída |

Nenhum pacote NuGet é necessário. Só o `Newtonsoft.Json` exige instalação:

```powershell
dotnet add package Newtonsoft.Json
```

---

## 3. Arquivos e caminhos

### `File`

| Método | Para quê |
|---|---|
| `File.ReadAllText(caminho)` | Lê o arquivo inteiro como `string`. Simples, bom para arquivos pequenos. |
| `File.ReadAllTextAsync(caminho)` | Versão assíncrona (use com `await`). |
| `File.WriteAllText(caminho, texto)` | Grava o texto, **sobrescrevendo** o arquivo se ele existir. |
| `File.Exists(caminho)` | Verifica se existe antes de ler. |
| `File.OpenRead(caminho)` | Abre um `Stream` de leitura (para `DeserializeAsync` e arquivos grandes). |
| `File.Create(caminho)` | Abre um `Stream` de escrita, criando/zerando o arquivo (para `SerializeAsync`). |

### `Path` e `AppContext`

| Membro | Para quê |
|---|---|
| `Path.Combine(a, b, ...)` | Monta caminhos com o separador correto do sistema. Nunca concatene com `+ "\\" +`. |
| `AppContext.BaseDirectory` | Pasta onde o programa **está rodando** (`bin\Debug\net10.0\`). É estável, não depende de como você executa. |
| `Directory.GetCurrentDirectory()` | Diretório atual do processo. **Evite para localizar arquivos**: muda conforme o programa é iniciado (terminal x Visual Studio). |

### Cuidado principal: o arquivo precisa estar na pasta de saída

O programa roda em `bin\Debug\net10.0\`, e não na pasta do código. Se o JSON não for copiado para lá, você recebe `FileNotFoundException`.

Solução: marcar o arquivo para ser copiado no build, no `.csproj`:

```xml
<ItemGroup>
  <None Update="arquivo.json" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

Se o arquivo estiver em outra pasta (como a da solução, um nível acima), use `Include` com caminho relativo e `Link`:

```xml
<ItemGroup>
  <None Include="..\arquivo.json" Link="arquivo.json" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

No Visual Studio, o equivalente é selecionar o arquivo, `F4`, e mudar **Copiar para o Diretório de Saída** para **Copiar se for mais novo**.

---

## 4. JsonSerializer

**O que é:** a classe estática que converte entre texto JSON e objetos C#, nos dois sentidos.
**Quando usar:** sempre que você puder descrever o formato do JSON com classes ou `record`s. É o caminho padrão.

### Desserializar (JSON → objeto)

```csharp
Playlist? p = JsonSerializer.Deserialize<Playlist>(texto, opcoes);
```

| Sobrecarga | Entrada |
|---|---|
| `Deserialize<T>(string, options)` | Texto JSON |
| `Deserialize<T>(Stream, options)` | Fluxo (arquivo aberto) |
| `DeserializeAsync<T>(Stream, options, ct)` | Fluxo, de forma assíncrona |

**O `<T>` é o molde.** Ele precisa ter o mesmo formato da **raiz** do JSON:

- Raiz `{ ... }` → um tipo com propriedades (classe/record).
- Raiz `[ ... ]` → `List<T>` ou `T[]`.

Se não combinar (esperava lista e encontrou objeto), ocorre `JsonException`.

O retorno é **anulável** (`T?`), porque o texto `null` é um JSON válido. Trate o caso:

```csharp
if (p is null) { /* arquivo vazio ou "null" */ }
```

### Serializar (objeto → JSON)

```csharp
string json = JsonSerializer.Serialize(p, opcoes);
```

| Sobrecarga | Saída |
|---|---|
| `Serialize<T>(value, options)` | `string` |
| `SerializeAsync<T>(Stream, value, options, ct)` | Escreve direto em um fluxo |

### Como o mapeamento funciona

- O serializador casa **nome de propriedade JSON ↔ nome de propriedade C#**. Por padrão a comparação **diferencia maiúsculas de minúsculas** (`titulo` ≠ `Titulo`). Veja [opções](#5-jsonserializeroptions).
- Listas JSON viram `List<T>`; objetos aninhados viram o tipo da propriedade correspondente. É preciso um tipo para cada nível.
- `record` posicional (`record Musica(string Titulo, ...)`) funciona: os parâmetros do construtor são preenchidos pelo JSON.
- Campos JSON que não existem no tipo são **ignorados** (sem erro). Campos do tipo que não existem no JSON ficam com o valor padrão (`null`, `0`, ...).

### Cuidados

- Propriedade que vem **vazia, `0` ou `null` sem erro** quase sempre é diferença de nome/maiúsculas. Suspeite das opções.
- Tipos de referência não anuláveis (`string`) **aceitam `null` silenciosamente** por padrão. Se um campo pode faltar ou ser `null` no JSON, declare como anulável (`string?`).
- Objetos desserializados com **`record` posicional são somente leitura** (`init`). Para "alterar", use `with` ([seção 15](#15-recursos-de-c-usados-no-projeto)).

---

## 5. JsonSerializerOptions

**O que é:** o objeto que configura como a conversão acontece.
**Quando usar:** quase sempre. Os valores padrão raramente servem para JSON do mundo real.

```csharp
var opcoes = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters = { new JsonStringEnumConverter() }
};
```

| Propriedade | O que faz | Quando usar |
|---|---|---|
| `PropertyNameCaseInsensitive` | Na **leitura**, não diferencia maiúsculas de minúsculas | JSON em `camelCase` e classes em `PascalCase` |
| `PropertyNamingPolicy` | Na **escrita** (e na leitura), converte os nomes. `JsonNamingPolicy.CamelCase` gera `camelCase` | Gerar JSON no padrão `camelCase` |
| `WriteIndented` | Saída com quebras de linha e indentação | Arquivos legíveis por pessoas |
| `DefaultIgnoreCondition` | `WhenWritingNull` omite propriedades `null` na saída | JSON de saída mais enxuto |
| `Converters` | Lista de conversores personalizados ou prontos (`JsonStringEnumConverter`) | Enums como texto, formatos especiais |
| `NumberHandling` | `JsonNumberHandling.AllowReadingFromString` aceita `"123"` como número | JSON com números entre aspas |
| `AllowTrailingCommas` | Tolera vírgula sobrando no fim | JSON escrito à mão |
| `ReadCommentHandling` | `JsonCommentHandling.Skip` ignora comentários | JSON com comentários |
| `IncludeFields` | Inclui campos públicos (não só propriedades) | Tipos com campos em vez de propriedades |
| `UnmappedMemberHandling` | `JsonUnmappedMemberHandling.Disallow` falha se o JSON tiver campos que o tipo não tem | Validação estrita |
| `RespectNullableAnnotations` | Falha se um `null` chegar a uma propriedade não anulável (.NET 9+) | Validação de campos obrigatórios |

### Atalho: perfil `Web`

```csharp
var opcoes = new JsonSerializerOptions(JsonSerializerDefaults.Web);
```

Já liga `camelCase`, comparação sem diferenciar maiúsculas e leitura de números como texto. Depois você pode somar `WriteIndented`, `Converters` etc.

(Existe também `JsonSerializerOptions.Web` estático, mas ele é **somente leitura**: não aceita adicionar conversores. Para personalizar, crie o seu com `new`.)

### Cuidados

- **Reutilize a instância.** Crie as opções uma vez (por exemplo, um campo `static readonly`) e passe em todas as chamadas. Criar um objeto novo a cada chamada é lento, porque o serializador mantém um cache por instância.
- Depois do primeiro uso, as opções ficam **imutáveis**: tentar alterá-las lança `InvalidOperationException`.

---

## 6. Atributos

Ajustam o comportamento **por propriedade ou tipo**, direto na declaração. Namespace: `System.Text.Json.Serialization`.

| Atributo | O que faz | Exemplo |
|---|---|---|
| `[JsonPropertyName("x")]` | Fixa o nome da propriedade no JSON | `[property: JsonPropertyName("total_gasto")]` |
| `[JsonIgnore]` | Não lê nem grava a propriedade | Campos calculados que não vão ao JSON |
| `[JsonIgnore(Condition = ...)]` | Ignora sob condição (ex.: `WhenWritingNull`) | Omitir só se for `null` |
| `[JsonRequired]` | Falha se o campo não vier no JSON | Campos obrigatórios |
| `[JsonInclude]` | Inclui membro que não seria incluído (campo ou getter não público) | Campos públicos |
| `[JsonConstructor]` | Escolhe qual construtor usar | Tipos com vários construtores |
| `[JsonPropertyOrder(n)]` | Define a ordem das propriedades na saída | Controlar o layout do JSON gerado |
| `[JsonConverter(typeof(X))]` | Associa um conversor ao tipo ou propriedade | Enums, datas, formatos especiais |
| `[JsonExtensionData]` | Guarda os campos "sobrando" em um dicionário | Preservar campos desconhecidos |

### Atributo em `record` posicional

No parâmetro do construtor, é preciso dizer a que o atributo se aplica, usando o prefixo `property:`:

```csharp
public record Musica(
    [property: JsonPropertyName("titulo_original")] string Titulo,
    int DuracaoSegundos);
```

Sem o `property:`, o atributo é aplicado ao **parâmetro**, e o `JsonPropertyName` não surte efeito.

---

## 7. Enums

Por padrão, o enum é lido e escrito como **número** (`0`, `1`, `2`...). Para trabalhar com **texto**, use o `JsonStringEnumConverter`.

**Como usar**, de duas formas:

```csharp
// 1) no enum, vale para todos os usos dele
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Estado { Ativo, Inativo }

// 2) nas opções, vale para todos os enums da chamada
var opcoes = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
```

**Detalhes:**

- Ao **ler**, o conversor aceita o nome **sem diferenciar maiúsculas de minúsculas** (`"ativo"`, `"Ativo"` e `"ATIVO"` funcionam).
- Ao **escrever**, o texto sai com o nome do membro (`"Ativo"`). Para outro estilo (por exemplo `camelCase`, `"ativo"`), passe uma política: `new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)`.
- O nome do JSON precisa corresponder a um **membro existente** do enum. Um erro de digitação no enum (`Entreguem` em vez de `Entregue`) faz o valor `"entregue"` falhar com `JsonException`.
- Por padrão, o conversor também aceita números. Para proibir, use `allowIntegerValues: false`.

---

## 8. Datas, números e cultura

### Datas

- O formato JSON esperado é **ISO 8601**: `"2026-12-20T14:30:00Z"`.
- Esse valor desserializa direto para `DateTime` (ou `DateTimeOffset`). O `Z` indica UTC, e o `DateTime` resultante vem com `Kind = Utc`.
- `DateTimeOffset` guarda também o deslocamento do fuso, e costuma ser mais seguro para datas que vêm de fora.

**Mudar de fuso:**

| Membro | Para quê |
|---|---|
| `TimeZoneInfo.FindSystemTimeZoneById(id)` | Obtém um fuso pelo identificador |
| `TimeZoneInfo.ConvertTimeFromUtc(data, fuso)` | Converte de UTC para o fuso |
| `TimeZoneInfo.ConvertTime(dataOffset, fuso)` | Converte um `DateTimeOffset` |

O identificador do horário de Brasília é `"E. South America Standard Time"` no Windows e `"America/Sao_Paulo"` em Linux/macOS. Em versões recentes do .NET, o id no formato do Linux também costuma funcionar no Windows quando o ICU está disponível. Confirme no seu ambiente.

### Valores monetários

Use **`decimal`** para dinheiro (nunca `double` ou `float`), para evitar erros de arredondamento binário. O JSON `4500.00` desserializa para `decimal` sem problema.

### Cultura ao exibir

A conversão **JSON ↔ objeto** é sempre independente de cultura (usa ponto decimal). Já o que você imprime no console depende da cultura da máquina:

```csharp
using System.Globalization;

var br = new CultureInfo("pt-BR");
Console.WriteLine(valor.ToString("C", br));        // R$ 1.234,50
Console.WriteLine(valor.ToString("N2", br));       // 1.234,50
Console.WriteLine(data.ToString("dd/MM/yyyy HH:mm", br));
```

Em interpolação, a mesma formatação funciona assim: `$"{valor:N2}"` (usa a cultura atual).

---

## 9. JsonConverter personalizado

**O que é:** uma classe que ensina o serializador a ler e/ou escrever um tipo em um formato fora do padrão.
**Quando usar:** quando o JSON traz o dado em um formato que as opções e atributos não resolvem. Exemplo: número que chega às vezes como `25.5` e às vezes como `"25,50"`.

**Estrutura:** herdar de `JsonConverter<T>` e implementar dois métodos.

```csharp
public class ConversorExemplo : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // reader.TokenType diz o que há no JSON neste ponto (Number, String, Null...)
        // devolva o valor convertido
        throw new NotImplementedException();
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        // escreva o valor com writer.WriteNumberValue(...), writer.WriteStringValue(...)
        throw new NotImplementedException();
    }
}
```

**Como registrar:**

```csharp
// por atributo, em uma propriedade ou tipo
[JsonConverter(typeof(ConversorExemplo))]

// ou nas opções, para todo o tipo T
opcoes.Converters.Add(new ConversorExemplo());
```

**Ferramentas úteis dentro do `Read`:**

| Membro | Para quê |
|---|---|
| `reader.TokenType` | Descobrir se o valor é número, texto, `null`... (`JsonTokenType`) |
| `reader.GetString()` | Ler como texto |
| `reader.GetDecimal()`, `GetInt32()`, `GetDateTime()` | Ler como número/data |
| `reader.TryGetDecimal(out var v)` | Tentar ler como número sem lançar exceção |
| `decimal.Parse(texto, cultura)` | Converter texto com vírgula, informando a cultura (`pt-BR`) |

**Cuidado:** o `Read` precisa tratar **todos os formatos** que o JSON pode trazer. Se aparecer um `TokenType` inesperado, lance `JsonException` com uma mensagem clara.

---

## 10. JsonNode (JSON dinâmico e editável)

**O que é:** uma representação em árvore do JSON, que você navega e **altera** sem criar classes.
**Quando usar:** estrutura desconhecida, mudanças pontuais (adicionar/remover/renomear um campo) ou quando não vale a pena modelar tudo.
Namespace: `System.Text.Json.Nodes`.

### Tipos

| Tipo | Representa |
|---|---|
| `JsonNode` | Base de qualquer valor |
| `JsonObject` | Objeto `{ }`, funciona como dicionário (`["chave"]`) |
| `JsonArray` | Array `[ ]`, funciona como lista (`[0]`, `Add`) |
| `JsonValue` | Valor simples (texto, número, bool) |

### Operações

```csharp
JsonNode raiz = JsonNode.Parse(texto)!;                    // ler
```

| Quero... | Como |
|---|---|
| Ler um campo | `raiz["nome"]` (devolve `JsonNode?`) |
| Navegar | `raiz["musicas"]![0]!["titulo"]` |
| Converter para valor | `(string?)node`, `(int)node`, ou `node.GetValue<int>()` |
| Tratar como objeto/array | `node.AsObject()`, `node.AsArray()` |
| Alterar/criar campo | `raiz["nome"] = "Novo";` |
| Remover campo | `raiz.AsObject().Remove("campo")` |
| Ver se o campo existe | `raiz.AsObject().ContainsKey("campo")` |
| Adicionar item a array | `array.Add(novoNode)` |
| Remover de array | `array.RemoveAt(i)` |
| Percorrer array | `foreach (JsonNode? item in array)` |
| Percorrer campos de um objeto | `foreach (var par in obj)` → `par.Key`, `par.Value` |
| Criar do zero | `new JsonObject { ["titulo"] = "X", ["duracao"] = 200 }` |
| Copiar | `node.DeepClone()` |
| Gerar texto | `raiz.ToJsonString(opcoes)` |

### Cuidados

- O indexador devolve **`null` se a chave não existir**. É daí que vêm os `!` e `?` no código. Decida: assumir que o campo existe (`!`) ou tratar a ausência.
- `GetValue<int>()` e a conversão explícita lançam exceção se o tipo do JSON for outro.
- Um nó só pode ter **um pai**. Para reaproveitar um nó em outro lugar, use `DeepClone()` ou remova-o do pai original antes.
- **Renomear um campo** não tem método pronto: leia o valor, crie o campo com o nome novo e remova o antigo.
- Para modificar vários nós, percorra o `JsonArray` com `foreach` e altere cada item (os nós são referências, então a alteração vale na árvore original).

---

## 11. JsonDocument e JsonElement (leitura rápida)

**O que é:** uma visão **somente leitura** do JSON, mais leve e rápida que o `JsonNode`.
**Quando usar:** consultas e somas sobre o JSON sem precisar alterá-lo nem criar classes.

```csharp
using JsonDocument doc = JsonDocument.Parse(texto);   // using é obrigatório
JsonElement raiz = doc.RootElement;
```

| Quero... | Como |
|---|---|
| Ler um campo (falha se não existir) | `raiz.GetProperty("nome")` |
| Ler um campo com segurança | `raiz.TryGetProperty("letra", out JsonElement e)` |
| Percorrer um array | `foreach (JsonElement e in arr.EnumerateArray())` |
| Percorrer campos de um objeto | `foreach (var p in obj.EnumerateObject())` → `p.Name`, `p.Value` |
| Tamanho do array | `arr.GetArrayLength()` |
| Converter o valor | `GetString()`, `GetInt32()`, `GetDecimal()`, `GetDateTime()`, `GetBoolean()` |
| Saber o tipo do valor | `elemento.ValueKind` (`JsonValueKind.String`, `Number`, `Object`, `Array`, `True`, `False`, `Null`) |

### Cuidados

- **`using` é obrigatório.** O documento usa memória de um pool, e sem descartar você causa pressão no coletor de lixo.
- **Não guarde um `JsonElement` depois de descartar o documento.** Se precisar, use `elemento.Clone()` antes.
- **Campo ausente x campo `null` são coisas diferentes:**
  - Campo ausente → `TryGetProperty` retorna `false`.
  - Campo presente com `null` → `TryGetProperty` retorna `true`, e `ValueKind == JsonValueKind.Null`.
  - Para saber se há "valor de verdade", teste as duas coisas.
- `GetString()` em um valor `null` devolve `null`, mas `GetInt32()` em um `null` lança exceção.

---

## 12. Utf8JsonReader e Utf8JsonWriter (baixo nível)

**`Utf8JsonReader`:** lê o JSON **token por token** (`StartObject`, `PropertyName`, `String`, `Number`, `EndArray`...), sem criar objetos.
**Quando usar:** arquivos muito grandes, em que carregar tudo na memória é inviável, ou dentro de `JsonConverter`.

```csharp
while (reader.Read())
{
    switch (reader.TokenType)
    {
        case JsonTokenType.PropertyName: /* reader.GetString() é o nome */ break;
        case JsonTokenType.Number:       /* reader.GetDecimal() */ break;
    }
}
```

É um `ref struct`: não pode ser guardado em campos, usado em métodos `async` nem em lambdas. Isso o torna trabalhoso, então deixe para o final dos estudos.

**`Utf8JsonWriter`:** escreve JSON manualmente (`WriteStartObject`, `WriteString`, `WriteNumber`...). Usado principalmente dentro do `Write` de conversores.

---

## 13. Erros e exceções

### `JsonException`

Lançada em JSON mal formado ou com tipo incompatível. Propriedades úteis:

| Propriedade | O que informa |
|---|---|
| `Message` | Descrição do problema |
| `Path` | Caminho do valor com problema (ex.: `$.pedidos[2].frete`) |
| `LineNumber` | Linha (começa em 0) |
| `BytePositionInLine` | Posição na linha |

```csharp
try { ... }
catch (JsonException ex)
{
    Console.WriteLine($"JSON inválido em {ex.Path}, linha {ex.LineNumber + 1}: {ex.Message}");
}
```

### Quadro de sintomas

| Sintoma | Causa provável |
|---|---|
| `FileNotFoundException` | Arquivo não copiado para a saída, ou caminho errado ([seção 3](#3-arquivos-e-caminhos)) |
| Propriedades `null`/`0`/vazias, sem erro | Diferença de nome ou maiúsculas, ou falta de `set`/`init` ([seção 5](#5-jsonserializeroptions)) |
| `JsonException` "could not be converted to List" | `<T>` não bate com a raiz (objeto x lista) |
| `JsonException` ao ler enum | Falta o `JsonStringEnumConverter`, ou nome do enum diferente do JSON |
| `JsonException` com `$.campo` no Path | Tipo do valor não bate com o da propriedade (texto onde esperava número) |
| `JsonException` "expected a ',' or '}'" | JSON mal formado (vírgula faltando/sobrando) |
| `NullReferenceException` depois do `Deserialize` | Resultado `null` usado sem checar |
| `KeyNotFoundException` / `InvalidOperationException` no `JsonDocument` | `GetProperty` em campo ausente |
| `InvalidOperationException` ao mexer nas opções | Opções já usadas ficam imutáveis |

---

## 14. LINQ

**O que é:** um conjunto de métodos para filtrar, transformar e agregar coleções. Funciona como uma linha de montagem encadeada.
**Quando usar:** em todas as consultas sobre os objetos desserializados.

```csharp
var resultado = playlist.Musicas
    .Where(m => m.DuracaoSegundos > 200)   // filtra
    .OrderBy(m => m.Titulo)                // ordena
    .Select(m => m.Titulo)                 // transforma
    .ToList();                             // executa e guarda
```

A expressão `m => ...` é uma **lambda**: "para cada `m`, faça isto".

### Operadores principais

| Operador | O que faz | Exemplo de uso |
|---|---|---|
| `Where(cond)` | Mantém só os itens que atendem | `.Where(m => m.Letra is not null)` |
| `Select(f)` | Transforma cada item em outra coisa | `.Select(m => m.Titulo)` |
| `SelectMany(f)` | "Achata" listas dentro de listas em uma só | `playlists.SelectMany(p => p.Musicas)` |
| `GroupBy(chave)` | Agrupa por uma chave (cada grupo tem `Key` e os itens) | `.GroupBy(m => m.Artista)` |
| `OrderBy` / `OrderByDescending` | Ordena | `.OrderByDescending(m => m.DuracaoSegundos)` |
| `ThenBy` | Critério de desempate | `.OrderBy(...).ThenBy(...)` |
| `Sum(f)` | Soma um valor calculado | `.Sum(m => m.DuracaoSegundos)` |
| `Count()` / `Count(cond)` | Conta itens | `.Count(m => m.DuracaoSegundos > 200)` |
| `Max(f)` / `Min(f)` / `Average(f)` | Maior, menor, média | `.Max(m => m.DuracaoSegundos)` |
| `MaxBy(f)` / `MinBy(f)` | Devolve **o item** com maior/menor valor | `.MaxBy(m => m.DuracaoSegundos)` |
| `Any(cond)` / `All(cond)` | Existe algum? / Todos atendem? | `.Any(m => m.Letra is null)` |
| `First` / `FirstOrDefault` | Primeiro item (o segundo devolve `null` se não houver) | `.FirstOrDefault(m => m.Titulo == "X")` |
| `Distinct` / `DistinctBy` | Remove repetidos | `.DistinctBy(m => m.Artista)` |
| `Take(n)` / `Skip(n)` | Primeiros n / pula n | `.Take(3)` |
| `ToList()` / `ToArray()` | Executa a consulta e guarda o resultado | |
| `ToDictionary(chave, valor)` | Cria um dicionário | `.ToDictionary(m => m.Titulo, m => m.DuracaoSegundos)` |

### Trabalhando com `GroupBy`

O resultado é uma coleção de grupos. Cada grupo é uma lista dos itens que compartilham a chave, e tem a propriedade `Key`:

```csharp
foreach (var grupo in musicas.GroupBy(m => m.Artista))
{
    Console.WriteLine($"{grupo.Key}: {grupo.Count()} músicas, {grupo.Sum(m => m.DuracaoSegundos)}s");
}
```

### Cuidados

- **Execução adiada:** `Where`, `Select` etc. só executam quando você itera o resultado ou chama `ToList()`/`Sum()`/`Count()`. Para guardar o resultado e usá-lo várias vezes, termine com `ToList()`.
- `First()` lança exceção em coleção vazia. Use `FirstOrDefault()` e trate o `null`.
- `Sum` sobre `decimal` devolve `decimal`, e sobre `int` devolve `int` (atenção a estouros em somas muito grandes).
- Dividir cálculos em **variáveis intermediárias** ajuda a depurar: imprima cada etapa quando o resultado vier estranho.

---

## 15. Recursos de C# usados no projeto

### Instruções de nível superior (top-level statements)

O `Program.cs` não tem `Main`. A regra de ordem do arquivo é: `using` → **instruções** → **declarações de tipo** (`class`, `record`, `enum`). Declarar tipos antes das instruções causa o erro **CS8803**. Alternativa mais organizada: colocar os tipos em outro arquivo.

### `record`

Tipo para dados. A forma posicional declara tudo em uma linha:

```csharp
public record Musica(string Titulo, int DuracaoSegundos);
```

| Característica | Detalhe |
|---|---|
| Propriedades | Geradas como `init` (só recebem valor na criação) |
| Igualdade | Compara **valores**, não referências (`m1 == m2` é `true` se tudo for igual) |
| Impressão | `ToString()` já mostra todas as propriedades |
| Cópia com alteração | `var nova = original with { Titulo = "Outro" };` |
| Membros extras | Pode ter propriedades calculadas e métodos no corpo: `public int Minutos => DuracaoSegundos / 60;` |

### Anulabilidade (`Nullable` habilitado no `.csproj`)

| Sintaxe | Significado |
|---|---|
| `string` | Não pode ser `null` (o compilador avisa se puder) |
| `string?` | Pode ser `null` |
| `x ?? "padrão"` | Usa o valor padrão se `x` for `null` |
| `x?.Length` | Acessa só se `x` não for `null`; senão, resulta em `null` |
| `x ??= valor` | Atribui só se `x` for `null` |
| `x is null` / `x is not null` | Teste de nulidade |
| `x!` | "Garanto que não é null" (suprime o aviso; se estiver errado, quebra na execução) |

Os avisos do compilador sobre `null` (ex.: CS8600) apontam riscos reais. Resolva-os, em vez de suprimir.

### Interpolação de texto

```csharp
Console.WriteLine($"{nome}: {valor:N2} em {data:dd/MM/yyyy}");
```

### `enum`

```csharp
public enum Estado { Ativo, Inativo }
```

Útil para valores fixos. Combina com `switch`:

```csharp
string texto = estado switch
{
    Estado.Ativo   => "em uso",
    Estado.Inativo => "parado",
    _              => "desconhecido"
};
```

### Convenções de nome

| Elemento | Padrão |
|---|---|
| Tipos, propriedades, métodos | `PascalCase` |
| Variáveis locais, parâmetros | `camelCase` |
| JSON (convenção comum) | `camelCase` |

---

## 16. Newtonsoft.Json (comparação)

Biblioteca de terceiros, mais antiga, muito presente em projetos legados. Instalação: `dotnet add package Newtonsoft.Json`.

| Tarefa | `System.Text.Json` | `Newtonsoft.Json` |
|---|---|---|
| Desserializar | `JsonSerializer.Deserialize<T>(texto)` | `JsonConvert.DeserializeObject<T>(texto)` |
| Serializar | `JsonSerializer.Serialize(obj)` | `JsonConvert.SerializeObject(obj)` |
| JSON dinâmico | `JsonNode` / `JsonObject` / `JsonArray` | `JToken` / `JObject` / `JArray` |
| Parse dinâmico | `JsonNode.Parse(texto)` | `JObject.Parse(texto)` / `JToken.Parse(texto)` |
| Renomear propriedade | `[JsonPropertyName("x")]` | `[JsonProperty("x")]` |
| Ignorar | `[JsonIgnore]` | `[JsonIgnore]` |
| Comparação de nomes | Diferencia maiúsculas por padrão | **Não** diferencia por padrão |
| Enum como texto | `JsonStringEnumConverter` | `StringEnumConverter` |
| Configurações | `JsonSerializerOptions` | `JsonSerializerSettings` |
| Velocidade/memória | Em geral mais rápido, menos alocações | Mais recursos prontos, mais flexível |

**Quando usar o Newtonsoft:** projeto que já depende dele, ou recurso que o `System.Text.Json` não cobre. Em projetos novos, prefira o `System.Text.Json`. Cuidado para não misturar atributos das duas bibliotecas: cada uma ignora os da outra.

---

## 17. Mapa tarefas → ferramentas

Para cada grupo de tarefas do [TAREFAS.md](TAREFAS.md), o que consultar neste documento.

| Tarefa | Tema | Onde olhar |
|---|---|---|
| A1 | Modelar o JSON em tipos | Seções [4](#4-jsonserializer) (como o mapeamento funciona) e [15](#15-recursos-de-c-usados-no-projeto) (`record`, anulabilidade) |
| A2 | Ler arquivo e desserializar | Seções [3](#3-arquivos-e-caminhos), [4](#4-jsonserializer) e [5](#5-jsonserializeroptions) |
| A3 | `status` como enum | Seção [7](#7-enums) |
| A4 | Campo ausente | Seções [4](#4-jsonserializer) (cuidados) e [15](#15-recursos-de-c-usados-no-projeto) (anulabilidade) |
| A5 | Tratar JSON inválido | Seção [13](#13-erros-e-exceções) |
| B1 a B6 | Consultas | Seção [14](#14-linq) (`Where`, `Sum`, `GroupBy`, `SelectMany`, `OrderByDescending`) e seção [8](#8-datas-números-e-cultura) (formatar a saída) |
| C1 a C4 | Gerar um novo JSON | Seções [4](#4-jsonserializer) (`Serialize`), [5](#5-jsonserializeroptions) (`WriteIndented`, `DefaultIgnoreCondition`), [6](#6-atributos) (`JsonPropertyName`), [3](#3-arquivos-e-caminhos) (`File.WriteAllText`) |
| D1 a D5 | Editar sem classes | Seção [10](#10-jsonnode-json-dinâmico-e-editável) |
| E1, E2 | Leitura somente leitura | Seção [11](#11-jsondocument-e-jsonelement-leitura-rápida) |
| F1 | Conversor de decimal | Seção [9](#9-jsonconverter-personalizado) e [12](#12-utf8jsonreader-e-utf8jsonwriter-baixo-nível) |
| F2 | Fuso horário | Seção [8](#8-datas-números-e-cultura) e [9](#9-jsonconverter-personalizado) |
| F3 | Comparar dois JSONs | Seções [10](#10-jsonnode-json-dinâmico-e-editável) e [11](#11-jsondocument-e-jsonelement-leitura-rápida) |
| F4 | Newtonsoft | Seção [16](#16-newtonsoftjson-comparação) |

---

## 18. Referências

Documentação oficial (Microsoft Learn), buscando pelos termos:

- "System.Text.Json overview"
- "How to serialize and deserialize JSON in .NET"
- "How to customize property names and values with System.Text.Json"
- "How to write custom converters for JSON serialization"
- "Use JsonNode / JsonDocument"
- "LINQ overview" e "Standard Query Operators"
- "Records (C# reference)" e "Nullable reference types"
- "Compare Newtonsoft.Json to System.Text.Json, and migrate"

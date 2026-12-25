# Processamento de Transações

API em .NET 8 que recebe transações de cartão, calcula o valor líquido com as taxas do estabelecimento e grava o resultado no SQL Server. Foi feita para o teste técnico de Trainee de Desenvolvimento.

| Endpoint | O que faz |
|---|---|
| `POST /transactions/process` | Calcula o valor líquido, grava a transação e devolve o que foi gravado. |
| `GET /transactions` | Lista as transações gravadas. Filtros opcionais: `merchantId` e `nsu`. |

## Como rodar

### 1. Pré-requisitos

- SDK do .NET 8 ou mais novo (`dotnet --version`). O projeto é `net8.0`; em uma máquina que só tem um runtime mais novo, ele roda nesse runtime (`RollForward` no `.csproj`).
- SQL Server, em qualquer edição (Developer, Express, LocalDB ou contêiner).

```bash
git clone https://github.com/guiicauaaa/processamento-transacoes.git
cd processamento-transacoes
```

### 2. Banco de dados

Os scripts estão na pasta `sql/` e são os do enunciado, sem alteração.

1. Crie um banco vazio chamado `ProcessamentoTransacoes`.
2. Nesse banco, execute `sql/01_criacao_tabelas.sql` e depois `sql/02_seed.sql`.

Pelo SSMS (ou pelo VS Code com a extensão MSSQL): rode `CREATE DATABASE ProcessamentoTransacoes;`, abra cada arquivo, selecione o banco `ProcessamentoTransacoes` e execute.

Pelo `sqlcmd`, com autenticação do Windows (troque `localhost` pelo nome do seu servidor, se for outro):

```bash
sqlcmd -S localhost -E -C -Q "CREATE DATABASE ProcessamentoTransacoes;"
sqlcmd -S localhost -E -C -b -d ProcessamentoTransacoes -f 65001 -i sql/01_criacao_tabelas.sql
sqlcmd -S localhost -E -C -b -d ProcessamentoTransacoes -f 65001 -i sql/02_seed.sql
```

No SQL Server Express, o servidor é `-S "localhost\SQLEXPRESS"`; no LocalDB, `-S "(localdb)\MSSQLLocalDB"`. Mantenha as aspas: sem elas o terminal interpreta a barra invertida e os parênteses.

O `-f 65001` avisa que os arquivos estão em UTF-8 (o seed tem acentos). Se o seu `sqlcmd` não aceitar essa opção, rode sem ela. Com usuário e senha, troque `-E` por `-U usuario -P senha`.

Para conferir, esta consulta deve devolver 3, 10 e 0:

```sql
SELECT (SELECT COUNT(*) FROM Merchants), (SELECT COUNT(*) FROM MerchantFees), (SELECT COUNT(*) FROM ProcessedTransactions);
```

### 3. String de conexão

A string fica em `src/ProcessamentoTransacoes.Api/appsettings.json`, na chave `ConnectionStrings:BancoDeDados`. O valor que vem no repositório serve para um SQL Server na instância padrão da própria máquina, com autenticação do Windows:

```
Server=localhost;Database=ProcessamentoTransacoes;Trusted_Connection=True;TrustServerCertificate=True
```

Se o seu SQL Server for outro, use a string da linha correspondente:

| SQL Server | String de conexão |
|---|---|
| Express | `Server=localhost\SQLEXPRESS;Database=ProcessamentoTransacoes;Trusted_Connection=True;TrustServerCertificate=True` |
| LocalDB | `Server=(localdb)\MSSQLLocalDB;Database=ProcessamentoTransacoes;Trusted_Connection=True;TrustServerCertificate=True` |
| Usuário e senha (contêiner, por exemplo) | `Server=localhost,1433;Database=ProcessamentoTransacoes;User Id=sa;Password=SUA_SENHA;TrustServerCertificate=True` |

Há duas formas de informar a string:

- **Variável de ambiente** (não altera nenhum arquivo e vale mais que o `appsettings.json`). É o caminho indicado quando a string tem senha. Mantenha as aspas simples: com aspas duplas, um `$` na senha seria lido como variável.

  ```powershell
  # PowerShell
  $env:ConnectionStrings__BancoDeDados = 'Server=localhost\SQLEXPRESS;Database=ProcessamentoTransacoes;Trusted_Connection=True;TrustServerCertificate=True'
  ```

  ```bash
  # bash
  export ConnectionStrings__BancoDeDados='Server=localhost,1433;Database=ProcessamentoTransacoes;User Id=sa;Password=SUA_SENHA;TrustServerCertificate=True'
  ```

- **Editando o `appsettings.json`**. Dentro do JSON a barra invertida é dobrada: `localhost\\SQLEXPRESS`.

### 4. Executar

```bash
dotnet run --project src/ProcessamentoTransacoes.Api
```

Quando aparecer `Now listening on: http://localhost:5080`, a API está no ar. Abra esse endereço no navegador: ele leva direto ao Swagger. A API usa só HTTP, então não precisa de certificado de desenvolvimento.

## Como testar

- **Swagger**: abra `http://localhost:5080/swagger` e use "Try it out" em cada endpoint.
- **Arquivo `.http`**: `src/ProcessamentoTransacoes.Api/ProcessamentoTransacoes.Api.http` tem uma requisição pronta para cada linha da tabela abaixo (Visual Studio, Rider ou VS Code com a extensão REST Client).
- **Linha de comando**:

  ```powershell
  # PowerShell
  $corpo = '{"nsu":"NSU-0001","merchantId":"M003","paymentDate":"2026-12-23T10:00:00Z","paymentMethod":"debito","brand":"Visa","value":1180,"isAnticipated":false}'
  Invoke-RestMethod -Method Post -Uri http://localhost:5080/transactions/process -ContentType "application/json" -Body $corpo
  Invoke-RestMethod "http://localhost:5080/transactions?merchantId=M003"
  ```

  ```bash
  # bash
  curl -i -X POST http://localhost:5080/transactions/process -H "Content-Type: application/json" -d '{"nsu":"NSU-0001","merchantId":"M003","paymentDate":"2026-12-23T10:00:00Z","paymentMethod":"debito","brand":"Visa","value":1180,"isAnticipated":false}'
  curl "http://localhost:5080/transactions?merchantId=M003"
  ```

  No PowerShell 5.1, uma resposta 4xx aparece como erro em vermelho. É o esperado nos casos de 400, 404 e 409.

### Resultados esperados

| Requisição | Resposta |
|---|---|
| M003, `debito`, `Visa`, `value` 1180, sem antecipação (exemplo do enunciado) | `201`, `netValue` 1169 |
| A mesma, com `isAnticipated: true` e outro `nsu` (por exemplo, `NSU-0002`) | `201`, `netValue` 1157 |
| M001, `debito`, `Visa` (combinação sem taxa cadastrada) | `201`, `netValue` 0, transação gravada |
| `nsu` que já foi processado | `409`, nada é gravado nem alterado |
| `merchantId` que não existe | `404`, nada é gravado |
| Campo obrigatório faltando, `value` menor ou igual a zero, `paymentMethod` ou `brand` fora da lista, JSON malformado | `400`, nada é gravado |
| `GET /transactions`, com `merchantId`, com `nsu` ou com os dois | `200` e a lista (vazia quando nada combina) |

Cada `POST` precisa de um `nsu` novo: repetir um que já foi gravado dá `409`. Para repetir os testes do zero: `DELETE FROM ProcessedTransactions;`

### Formato das respostas

Sucesso (`201` no POST; o GET devolve uma lista de objetos iguais a este):

```json
{
  "id": 1,
  "nsu": "NSU-0001",
  "merchantId": "M003",
  "paymentDate": "2026-12-23T10:00:00Z",
  "paymentMethod": "debito",
  "brand": "Visa",
  "originalValue": 1180,
  "netValue": 1169,
  "isAnticipated": false,
  "processedAt": "2026-12-25T14:31:24.5400807Z"
}
```

Erro. Os erros dos dois endpoints (`400`, `404` de estabelecimento, `409`, `415` e `500`) saem no mesmo formato, o `ProblemDetails` da RFC 7807. Rota inexistente (`404`) e método errado (`405`) ficam com a resposta padrão do framework, sem corpo. No `400`, o campo `errors` diz qual campo foi recusado e por quê. Exemplos de um `409` e de um `400`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "NSU duplicado",
  "status": 409,
  "detail": "Já existe uma transação processada com o NSU 'NSU-0001'.",
  "traceId": "00-19e420c3a3d9b2899a3249e601c186f1-b9d6de6fd37b6990-00"
}
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Dados inválidos",
  "status": 400,
  "errors": {
    "value": ["O campo value deve ser um inteiro maior que zero (centavos)."],
    "paymentDate": ["O campo paymentDate é obrigatório."]
  },
  "traceId": "00-5773cef39147c65fafde4f654f9249c3-3aac9bafd8bbdfd8-00"
}
```

## Critérios de avaliação

### Corretude funcional

- **Cálculo**: `valorLiquido = value - (value * (taxa + taxaAntecipacao))`. A taxa vem de `MerchantFees` (estabelecimento + forma de pagamento + bandeira). A taxa de antecipação vem de `Merchants.AnticipationFee` e só entra quando `isAnticipated` é `true`.
- **Arredondamento**: sempre para cima (`Math.Ceiling`), uma única vez, sobre o resultado final. Exemplo do enunciado: 1180 com taxa de 1% dá 1168,20 e vira 1169.
- **Conta em `decimal`**: as taxas são `DECIMAL(5,4)` no banco e a conta é exata. Com `double`, uma dízima binária pode empurrar o arredondamento um centavo para cima (por exemplo, 100 com taxa de 35% mais 4% de antecipação: em `double`, 0,35 + 0,04 não dá exatamente 0,39, a conta sai 61,00000000000001 e viraria 62).
- **Taxa inexistente**: sem taxa cadastrada para a combinação, o valor líquido é 0 e a transação é gravada com `201`, com ou sem antecipação.
- **NSU duplicado**: `409`, sem gravar nem alterar nada. Vale também para dois pedidos simultâneos com o mesmo NSU: a regra `UNIQUE` do banco decide e o segundo recebe `409`, nunca `500`.
- **Listagem**: os dois filtros são opcionais e podem ser combinados.

### Arquitetura em camadas

```
Controller  ->  Service  ->  Repository  ->  DbContext (EF Core)  ->  SQL Server
```

| Camada | Classe | Responsabilidade |
|---|---|---|
| Controller | `TransacoesController` | Recebe a requisição e devolve a resposta. Não tem regra de negócio nem `try/catch`; só conversa com o Service. |
| Service | `TransacaoService` | Regras de negócio: valores aceitos, NSU duplicado, estabelecimento, taxas, cálculo e arredondamento. Só conversa com os repositories. |
| Repository | `TransacaoRepository`, `EstabelecimentoRepository` | Acesso ao banco, e só isso. São as únicas classes que usam o `DbContext`. |

As camadas se conhecem por interface (`ITransacaoService`, `ITransacaoRepository`, `IEstabelecimentoRepository`) e são ligadas por injeção de dependência no `Program.cs`, todas com tempo de vida `Scoped` (uma instância por requisição, o mesmo do `DbContext`).

### Organização do código

```
sql/                                   scripts do enunciado (tabelas e seed)
src/ProcessamentoTransacoes.Api/
  Controllers/                         entrada e saída HTTP
  Services/                            regras de negócio e cálculo
  Repositories/                        acesso ao banco
  Dados/                               DbContext e mapeamento das tabelas
  Entidades/                           classes que representam as tabelas
  Dtos/                                formato de entrada e de saída da API
  Excecoes/                            erros de negócio e a tradução deles em respostas HTTP
  Program.cs                           configuração e injeção de dependência
tests/ProcessamentoTransacoes.Testes/  testes unitários (xUnit)
```

O código está em português. Ficam em inglês só os termos técnicos: as camadas, com o nome que o enunciado usa (Controller, Service, Repository), e os sufixos de convenção do .NET (Dto, Request, Response, Exception, DbContext, Async). O contrato também segue o enunciado, em inglês: rotas, campos do JSON, tabelas e colunas. A ligação entre os dois é explícita, com `[JsonPropertyName]` nos DTOs e com o mapeamento do EF Core em `Dados/Mapeamentos`. Os DTOs são separados das entidades.

### Boas práticas

- **Status HTTP**: `201` (com o cabeçalho `Location`), `200`, `400`, `404`, `409`, `415` (corpo sem `Content-Type: application/json`) e `500`.
- **Tratamento de erros em um lugar só**: o Service lança exceções de negócio e o `TratadorDeErros` transforma cada uma em resposta JSON. Erro inesperado vira `500` com mensagem genérica; o detalhe fica apenas no log. Requisição que o próprio servidor recusa antes de chegar ao controller (corpo acima do limite, por exemplo) mantém o status dele, como `413`.
- **Sem segredos no repositório**: a string de conexão padrão usa autenticação do Windows, sem senha. Senha entra por variável de ambiente, e a chave dos tokens JWT fica nos user secrets.
- **Acesso ao banco**: consultas assíncronas, com `CancellationToken`, e sem rastreamento (`AsNoTracking`) quando só leem.
- **Datas em UTC** na gravação e na resposta.

### Diferenciais

- **Validação de entrada**: campos obrigatórios, tamanho máximo dos textos (o das colunas: 50 em `nsu` e `merchantId`, 20 em `paymentMethod` e `brand`), `value` inteiro e maior que zero, `paymentMethod` e `brand` dentro da lista, data válida e JSON bem formado. As mensagens saem em português, com o nome do campo como no JSON.
- **Log estruturado** no Service: o recebimento, as taxas e o resultado de cada cálculo, e cada recusa feita por ele (valor fora da lista, NSU duplicado, estabelecimento inexistente).

  ```
  info: ProcessamentoTransacoes.Api.Services.TransacaoService[0]
        Transação recebida: NSU NSU-0001, estabelecimento M003, debito Visa, valor 1180, antecipada False
  info: ProcessamentoTransacoes.Api.Services.TransacaoService[0]
        Transação 1 processada: NSU NSU-0001, valor original 1180, taxa 0.0100, taxa de antecipação 0, valor líquido 1169
  warn: ProcessamentoTransacoes.Api.Services.TransacaoService[0]
        Transação recusada: já existe uma transação com o NSU NSU-0001
  ```

- **Testes unitários** da regra de cálculo e do fluxo do Service (87 casos, xUnit), com repositories falsos em memória:

  ```bash
  dotnet test
  ```

- **Swagger** e arquivo `.http` para testar sem instalar nada.

## Decisões e interpretações

O enunciado pede que as interpretações fiquem registradas. São estas:

1. **Estabelecimento inexistente devolve `404`.** O enunciado não define esse caso.
2. **Dados inválidos devolvem `400`**: campo obrigatório ausente ou vazio, texto maior que o limite, `value` menor ou igual a zero, `paymentMethod` ou `brand` fora da lista, data inválida e JSON malformado.
3. **Ordem das verificações**: primeiro os dados (`400`), depois o NSU duplicado (`409`), depois o estabelecimento (`404`).
4. **Maiúsculas e minúsculas** em `paymentMethod` e `brand` não fazem diferença na entrada. A transação é gravada na grafia do enunciado: `VISA` vira `Visa`. Espaços no começo e no fim dos textos são descartados antes de comparar e de gravar (o limite de tamanho vale para o texto como chegou).
5. **Datas em UTC.** `processedAt` é a hora do servidor em UTC. `paymentDate` com fuso (`-03:00`) é convertida para UTC; sem fuso, é tratada como UTC. As respostas sempre trazem o `Z`.
6. **"Sem taxa" é diferente de "taxa zero".** Sem linha em `MerchantFees`, o valor líquido é 0. Com uma taxa cadastrada de 0%, a conta é feita normalmente e a antecipação ainda é descontada.
7. **O NSU duplicado é barrado em dois pontos**: uma consulta antes de processar e, para pedidos simultâneos, a regra `UNIQUE` do banco. Nesse segundo caso o EF Core registra no log o erro devolvido pelo banco, e a resposta é `409` do mesmo jeito.
8. **A listagem** sai na ordem de gravação e não tem paginação, que o enunciado não pede. Filtro vazio é ignorado. A comparação de texto dos filtros segue as regras do banco, que na instalação padrão do SQL Server não diferencia maiúsculas de minúsculas. O mesmo vale para o NSU repetido: nessa instalação, `abc-1` e `ABC-1` são o mesmo NSU, e o segundo recebe `409`.
9. **O `merchantId` é gravado como está no cadastro.** Se chegar `m003` e o banco encontrar `M003`, grava `M003`.
10. **Banco criado pelos scripts do enunciado**, sem migrations. O `DEFAULT GETDATE()` de `ProcessedAt` não é usado, porque a API sempre envia a hora em UTC.
11. **`value` entre aspas** (`"1180"`) é aceito, que é o padrão do ASP.NET Core. Número com casas decimais é recusado.
12. **O NSU é gravado em `VARCHAR(50)`, como no enunciado.** Caracteres fora do alfabeto latino são convertidos pelo SQL Server e dois NSUs diferentes poderiam coincidir. Não tratei esse caso.
13. **Taxas de 100% ou mais** não são validadas, porque o cadastro de taxas está fora do escopo. Com elas o valor líquido seria zero ou negativo.

## Extra: autenticação JWT (opcional)

O enunciado diz que autenticação não é necessária. Por isso ela vem **desligada** e a API funciona como descrito acima, sem token. Deixei pronta por ser o padrão das APIs com que trabalho no dia a dia.

Para ligar em desenvolvimento:

1. Crie um token de teste. O comando mostra o token e guarda a chave de assinatura nos user secrets da sua máquina, fora do repositório:

   ```bash
   dotnet user-jwts create --project src/ProcessamentoTransacoes.Api
   ```

2. Ligue a exigência do token e rode a API:

   ```powershell
   # PowerShell (no bash: export Autenticacao__ExigirToken=true)
   $env:Autenticacao__ExigirToken = "true"
   dotnet run --project src/ProcessamentoTransacoes.Api
   ```

3. Envie o token no cabeçalho `Authorization`:

   ```powershell
   # PowerShell
   Invoke-RestMethod http://localhost:5080/transactions -Headers @{ Authorization = "Bearer SEU_TOKEN" }
   ```

   ```bash
   # bash
   curl http://localhost:5080/transactions -H "Authorization: Bearer SEU_TOKEN"
   ```

Com a autenticação ligada, os dois endpoints respondem `401` sem token ou com token inválido, vencido (há mais de 5 minutos, a tolerância padrão do ASP.NET Core) ou de outro emissor. O emissor e a audiência aceitos estão em `appsettings.Development.json`. O Swagger continua abrindo, mas não envia o token: use a linha de comando ou a requisição 12 do arquivo `.http`.

## Problemas comuns

- **Toda requisição devolve `500`**: a API não conseguiu falar com o banco. O motivo aparece no console onde ela está rodando. Confira o servidor (e o usuário e a senha, se houver) na string de conexão e se o banco `ProcessamentoTransacoes` foi criado. Depois de corrigir, reinicie a API: ela lê a string só ao iniciar, e o pool de conexões pode repetir o último erro por até 1 minuto.
- **SQL Server em contêiner e a conexão é recusada**: troque `localhost,1433` por `127.0.0.1,1433`.
- **`You must install or update .NET to run this application`**: a máquina tem versões diferentes do runtime do .NET e do ASP.NET Core. Defina `DOTNET_ROLL_FORWARD=LatestMajor` (no PowerShell, `$env:DOTNET_ROLL_FORWARD = "LatestMajor"`) e rode de novo.

## O que foi testado

- SQL Server 2022 em contêiner Linux, com os dois scripts da pasta `sql/`.
- API no .NET 8 (Linux) e, no Windows 11, nos runtimes 10 e 11.
- Não executei em um SQL Server instalado no Windows (Express ou LocalDB). As strings de conexão desses casos seguem o formato padrão da Microsoft.

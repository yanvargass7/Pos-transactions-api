# POS Transactions API

API HTTP síncrona em .NET 8 para processamento de transações POS, contemplando autorização, confirmação e desfazimento de transações.
A solução foi construída com Clean Architecture, PostgreSQL, Entity Framework Core, Repository Pattern, HMAC, OpenTelemetry básico, Polly e Docker Compose para infraestrutura local.

## Como Executar

### Pré-Requisitos

- .NET 8 SDK
- Docker Desktop

### Subir Infraestrutura

Na raiz do projeto:

```bash
docker compose up -d
```

Serviços disponíveis:

- PostgreSQL: `localhost:5432`
- PgAdmin: `http://localhost:5050`

Credenciais padrão:

```text
PostgreSQL
User: postgres
Password: postgres
Database: pos_transactions

PgAdmin
Email: admin@admin.com
Password: admin
```

### Executar Migrations

```bash
dotnet ef database update --project src/PosTransactions.Infrastructure --startup-project src/PosTransactions.Api
```

Via NuGet Package Manager Console do Visual Studio:

```powershell
Update-Database -Project PosTransactions.Infrastructure -StartupProject PosTransactions.Api
```

### Executar API

```bash
dotnet run --project src/PosTransactions.Api/PosTransactions.Api.csproj
```

Swagger:
Obs: no Swagger podemos visualizar os endpoints. Para testar as chamadas, a sugestão é usar Postman ou Insomnia,
pois a API exige autenticação HMAC.

Postman: ajustar a porta localhost de acordo com a porta em que a API estiver rodando. Preencher o body de acordo com o endpoint desejado e enviar a requisição.
https://localhost:7140/v1/pos/transactions/authorize
https://localhost:7140/v1/pos/transactions/confirm
https://localhost:7140/v1/pos/transactions/void

Observação: adicionar em scripts do Postman a geração do header HMAC para cada requisição, utilizando o segredo configurado na aplicação.

```javascript
const secret = "local-test-secret";
const timestamp = new Date().toISOString();
const body = pm.request.body.raw || "";
const payload = `${timestamp}.${body}`;
const signature = CryptoJS.HmacSHA256(payload, secret)
    .toString(CryptoJS.enc.Hex);
pm.request.headers.upsert({
    key: "X-Timestamp",
    value: timestamp
});
pm.request.headers.upsert({
    key: "X-Signature",
    value: signature
});
```

```text
http://localhost:5288/swagger
https://localhost:7140/swagger
```

## Arquitetura

```text
src/
|-- PosTransactions.Api
|   |-- Controllers
|   |-- Extensions
|   `-- Middleware
|-- PosTransactions.Application
|   |-- DTOs
|   |-- Interfaces
|   `-- Services
|-- PosTransactions.Domain
|   |-- Enums
|   `-- Models
|-- PosTransactions.Infrastructure
|   |-- ExternalServices
|   |-- Persistence
|   `-- Repositories
`-- PosTransactions.Tests
```

Fluxo principal:

```text
Controller
  -> Service
  -> Repository
  -> PostgreSQL

Service
  -> IExternalPosClient
  -> ExternalPosMockClient
  -> ExternalCallExecutor
  -> Polly resilience pipeline
```

Controllers não acessam repositories diretamente. A comunicação entre camadas ocorre por interfaces.

## Banco de Dados

Banco: PostgreSQL

Tabela principal: `Transactions`

Campos:

- `TransactionId`
- `NSU`
- `TerminalId`
- `Amount`
- `Status`
- `CreatedAt`
- `UpdatedAt`

Constraint de idempotência e concorrência:

```sql
UNIQUE ("TerminalId", "NSU")
```

Essa constraint garante que múltiplas instâncias da API não criem transações duplicadas para o mesmo terminal e NSU.

## Status da Transação

```csharp
public enum TransactionStatus
{
    Authorized = 1,
    Confirmed = 2,
    Voided = 3
}
```

## Endpoints

Todos os endpoints de transação exigem autenticação HMAC.

Base path:

```text
/v1/pos/transactions
```

### Autorizar Transação

```http
POST /v1/pos/transactions/authorize
```

Request:

```json
{
  "nsu": "123456",
  "amount": 199.90,
  "terminalId": "T-1000"
}
```

Response `200 OK`:

```json
{
  "nsu": "123456",
  "amount": 199.90,
  "terminalId": "T-1000",
  "transactionId": "0824e1a3-d010-4abf-9edd-c70fcda8ee1c"
}
```

Comportamento:

- Busca transação por `terminalId + nsu`.
- Se já existir, retorna a transação existente.
- Se não existir, chama o mock externo de autorização.
- Salva a transação como `Authorized`.
- Retorna `200 OK` com o `transactionId`.

### Confirmar Transação

```http
POST /v1/pos/transactions/confirm
```

Request:

```json
{
  "transactionId": "0824e1a3-d010-4abf-9edd-c70fcda8ee1c"
}
```

Response:

```http
204 No Content
```

Comportamento:

- Busca a transação por `transactionId`.
- Se já estiver `Confirmed`, retorna `204`.
- Se estiver `Authorized`, chama o mock externo de confirmação.
- Atualiza status para `Confirmed`.
- Retorna `204`.

### Desfazer Transação

```http
POST /v1/pos/transactions/void
```

Forma A, por `transactionId`:

```json
{
  "transactionId": "0824e1a3-d010-4abf-9edd-c70fcda8ee1c",
  "nsu": "",
  "terminalId": ""
}
```

Forma B, por `nsu + terminalId`:

```json
{
  "transactionId": "",
  "nsu": "123456",
  "terminalId": "T-1000"
}
```

Response:

```http
204 No Content
```

Comportamento:

- Se `transactionId` for informado, busca por ele.
- Se `transactionId` estiver vazio, exige `nsu + terminalId`.
- Chama o mock externo de desfazimento.
- Atualiza status para `Voided`.
- Se repetir o void, retorna `204` sem efeito adicional.

## Idempotência e Concorrência

O endpoint de autorização é idempotente por:

```text
TerminalId + NSU
```

Repetições com a mesma chave retornam o mesmo `transactionId`.

A proteção principal contra concorrência está no PostgreSQL:

```sql
UNIQUE ("TerminalId", "NSU")
```

Se duas instâncias tentarem criar a mesma transação ao mesmo tempo, apenas uma inserção será aceita. A outra request trata a duplicidade buscando o registro existente.

## Segurança HMAC

Headers obrigatórios:

```http
X-Timestamp
X-Signature
```

O segredo é configurado em:

```json
{
  "Security": {
    "HmacSecret": "local-test-secret"
  }
}
```

Payload assinado:

```text
{timestamp}.{body}
```

Algoritmo:

```text
HMAC-SHA256
```

Exemplo conceitual:

```text
X-Signature = HMACSHA256("{X-Timestamp}.{request-body}", HmacSecret)
```

Proteções:

- Bloqueia requisições sem `X-Signature` ou `X-Timestamp`.
- Bloqueia timestamp inválido.
- Bloqueia timestamp expirado.
- Bloqueia assinatura inválida.
- Janela de validade do timestamp: 5 minutos.

## Rate Limiting

A API aplica rate limiting global.

Configuração atual:

```text
20 requests por minuto
Sem fila
```

Quando excedido:

```http
429 Too Many Requests
```

Response:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "Rate limit exceeded. Try again later.",
  "instance": "/v1/pos/transactions/authorize"
}
```

Objetivo:

- Proteger a API contra rajadas.
- Reduzir pressão no banco.
- Evitar loops de clientes degradando o serviço.

## Resiliência

A comunicação com a dependência externa é feita por `IExternalPosClient`.

Implementação atual:

```text
ExternalPosMockClient
```

A dependência externa é simulada e retorna sucesso, mas todas as chamadas passam pelo `ExternalCallExecutor`, que aplica uma pipeline de resiliência com Polly.

### Timeout

Configuração:

```text
3 segundos
```

Quando excedido:

```http
504 Gateway Timeout
```

Objetivo:

- Evitar chamadas externas penduradas indefinidamente.

### Retry Controlado

Configuração:

```text
3 retries
Delay inicial de 200ms
Backoff exponencial
Jitter habilitado
```

Falhas tratadas:

- `TimeoutRejectedException`
- `HttpRequestException`

Objetivo:

- Recuperar falhas transitórias.
- Evitar retry storm com limite, backoff e jitter.

### Circuit Breaker

Configuração:

```text
50% de falhas
Janela de 30 segundos
Mínimo de 20 chamadas
Circuito aberto por 30 segundos
```

Falhas consideradas:

- `TimeoutRejectedException`
- `HttpRequestException`

Quando o circuito está aberto:

```http
503 Service Unavailable
```

Objetivo:

- Falhar rápido enquanto a dependência externa está degradada.
- Evitar falhas em cascata.

### Bulkhead / Concurrency Limiter

Configuração:

```text
50 chamadas externas simultâneas
100 chamadas aguardando em fila
```

Quando excedido:

```http
503 Service Unavailable
```

Objetivo:

- Impedir que uma dependência externa lenta consuma todos os recursos locais.
- Proteger threads, CPU e conexões.

## Observabilidade

### Correlation ID

Header:

```http
X-Correlation-ID
```

Se o cliente não enviar o header, a API gera um novo `Guid`.

O correlation id é:

- retornado no response header;
- incluído no contexto da requisição;
- incluído nas respostas de erro geradas pelo middleware.

### OpenTelemetry

Tracing básico configurado com:

- ASP.NET Core instrumentation
- HttpClient instrumentation
- Console exporter

Os traces aparecem no console onde a API está rodando.

Exemplo de span esperado:

```text
Activity.DisplayName: POST v1/pos/transactions/authorize
Activity.ActivitySourceName: Microsoft.AspNetCore
http.request.method: POST
http.response.status_code: 200
```

## Tratamento de Erros

A API possui middleware centralizado de exceções.

Mapeamentos principais:

| Exceção | Status |
|---|---:|
| `ArgumentException` | `400 Bad Request` |
| `KeyNotFoundException` | `404 Not Found` |
| `InvalidOperationException` | `409 Conflict` |
| `TimeoutRejectedException` | `504 Gateway Timeout` |
| `BrokenCircuitException` | `503 Service Unavailable` |
| `RateLimiterRejectedException` | `503 Service Unavailable` |

Observação: o `RateLimiterRejectedException` acima se refere ao limiter/bulkhead da pipeline externa com Polly. O rate limiting de entrada da API retorna `429 Too Many Requests`.

Exemplo:

```json
{
  "title": "Invalid request",
  "status": 400,
  "detail": "transactionId must be a valid GUID.",
  "instance": "/v1/pos/transactions/confirm",
  "traceId": "0HN...",
  "correlationId": "..."
}
```

## Docker

O `docker-compose.yml` sobe apenas a infraestrutura local:

- PostgreSQL
- PgAdmin

```bash
docker compose up -d
```

A API pode ser executada localmente pelo .NET SDK:

```bash
dotnet run --project src/PosTransactions.Api/PosTransactions.Api.csproj
```

## Testes

Executar:

```bash
dotnet test PosTransactions.sln
```

Testes unitários implementados em `TransactionServiceTests`:

- `Authorize_WhenTransactionExists_ShouldReturnExisting`
- `Authorize_WhenAuthorized_ShouldPersistTransaction`
- `Confirm_WhenTransactionIdInvalid_ShouldThrow`
- `Confirm_WhenTransactionNotFound_ShouldThrow`
- `Confirm_WhenStatusInvalid_ShouldThrow`
- `Confirm_WhenTransactionAuthorized_ShouldConfirmTransaction`
- `Void_WhenTransactionNotFound_ShouldThrow`
- `Void_WhenTransactionExists_ShouldVoidTransaction`

Esses testes cobrem os principais fluxos de serviço para autorização, confirmação e void, incluindo idempotência básica, persistência, validação de `transactionId`, transação não encontrada e transição de status inválida.

## Observações

- A API externa é simulada por `ExternalPosMockClient`.
- A API não depende de memória local para idempotência.
- A idempotência entre instâncias é sustentada pelo PostgreSQL.
- O `TransactionId` é gerado pela API e não pode ser escolhido pelo cliente.
- Na implementação atual, o `TransactionId` está como `Guid`.

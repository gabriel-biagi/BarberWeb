# BarberWeb

API REST para gerenciamento de uma barbearia, desenvolvida com **ASP.NET Core 8**, **Entity Framework Core 8** e **MySQL**. Projeto de estudo voltado à modelagem de domínio, regras de negócio, persistência, tratamento de erros e cálculo de disponibilidade de horários.

> **Status:** projeto em desenvolvimento. Atualmente, somente os recursos de **Profissional**, **Serviço** (catálogo) e **Cliente** possuem endpoints HTTP. As demais entidades e alguns serviços já existem no código, mas ainda não formam fluxos completos disponíveis pela API.

---

## Navegação

- [Visão geral](#visão-geral)
  - [Implementado no código](#implementado-no-código)
  - [Ainda não implementado como fluxo completo](#ainda-não-implementado-como-fluxo-completo)
- [Arquitetura](#arquitetura)
  - [Direção das dependências](#direção-das-dependências)
  - [Fluxo de uma requisição](#fluxo-de-uma-requisição)
- [Domínio](#domínio)
  - [Entidades](#entidades)
  - [Regras de domínio presentes no código](#regras-de-domínio-presentes-no-código)
- [Disponibilidade e datas](#disponibilidade-e-datas)
  - [`DateTimeProvider`](#datetimeprovider)
  - [Como o cálculo atual de disponibilidade funciona](#como-o-cálculo-atual-de-disponibilidade-funciona)
  - [Fluxo esperado para criar um agendamento](#fluxo-esperado-para-criar-um-agendamento)
- [Persistência](#persistência)
  - [Índices de unicidade](#índices-de-unicidade)
- [API](#api)
  - [Padrão de retorno e tratamento de erros](#padrão-de-retorno-e-tratamento-de-erros)
- [Stack](#stack)
- [Status atual e pendências técnicas](#status-atual-e-pendências-técnicas)
  - [Já presente](#já-presente)
  - [Próximas implementações](#próximas-implementações)
  - [Inconsistências e pontos de manutenção identificados](#inconsistências-e-pontos-de-manutenção-identificados)
- [Configuração e execução](#configuração-e-execução)
  - [Pré-requisitos](#pré-requisitos)
  - [Clone o projeto](#1-clone-o-projeto)
  - [Configure a connection string com User Secrets](#2-configure-a-connection-string-com-user-secrets)
  - [Aplique as migrations](#3-aplique-as-migrations)
  - [Execute a API](#4-execute-a-api)
  - [Execute os testes](#5-execute-os-testes)
- [Objetivo do projeto](#objetivo-do-projeto)

---

## Visão geral

O sistema está sendo construído para permitir que uma barbearia gerencie profissionais, serviços, horários de funcionamento, clientes e agendamentos.

### Implementado no código

- Endpoints de profissionais para listar, consultar por ID, cadastrar e desativar (exclusão lógica permanente, com cancelamento automático dos agendamentos futuros após confirmação).
- Endpoints do catálogo de serviços para listar, consultar por ID, cadastrar e editar. Não há exclusão de serviço por enquanto.
- Endpoints de clientes para listar, consultar por ID, cadastrar, editar e desativar (exclusão lógica permanente).
- Entidades de domínio para clientes, profissionais, serviços, ofertas de serviços, horários de funcionamento e agendamentos.
- Associação entre profissional e serviço por meio de `ProfessionalServiceOffering`, com preço e duração próprios para cada combinação.
- Modelagem de horários semanais por profissional, permitindo mais de um bloco de funcionamento no mesmo dia.
- Serviços e repositórios para consultar horários de funcionamento, duração de uma oferta e agendamentos existentes.
- `AvailableHoursService`, que calcula possíveis horários a partir do expediente, da duração do serviço e dos agendamentos consultados. Esse cálculo ainda não possui endpoint e tem limitações descritas em [Disponibilidade e datas](#disponibilidade-e-datas).
- Persistência com EF Core e MySQL, incluindo migrations e índices de unicidade.
- Retorno de operações da aplicação com `Result` e `Result<T>`, além de tratamento global de exceções na API.
- Testes de domínio e de aplicação com xUnit e Moq.
- Padronização de telefone: `PhoneNumberNormalizer` formata a entrada e `PhoneNumberRules` valida o número no domínio.

### Ainda não implementado como fluxo completo

- Endpoints e casos de uso para ofertas e horários de funcionamento.
- Endpoint para consultar horários disponíveis.
- Criação de agendamentos com validação completa de expediente, horários passados e conflitos.
- Remarcação de agendamentos e cancelamento solicitado por cliente ou profissional (hoje só existe o cancelamento automático causado pela desativação de um profissional ou cliente).
- Aviso automático ao cliente (SMS ou email) sobre cancelamentos.
- Histórico de alterações de agendamento.
- Autenticação e autorização.

---

## Arquitetura

O projeto utiliza uma arquitetura em camadas, com separação entre domínio, aplicação, infraestrutura e API.

```text
BarberWeb/
├── src/
│   ├── BarberWeb.Api/             # Controllers, middleware e configuração HTTP
│   ├── BarberWeb.Application/    # Services, DTOs, Result Pattern e casos de uso
│   ├── BarberWeb.Domain/         # Entidades, regras de domínio, exceções e contratos
│   └── BarberWeb.Infrastructure/ # EF Core, DbContext, migrations e repositórios
└── tests/
    ├── BarberWeb.Domain.Tests/       # Testes das entidades de domínio
    └── BarberWeb.Application.Tests/  # Testes dos services
```

### Direção das dependências

```text
Api → Application → Domain
Api → Infrastructure → Domain
```

A API referencia `Application` e `Infrastructure` para configurar a injeção de dependência. `Application` e `Infrastructure` dependem de `Domain`. O projeto `Domain` não depende das demais camadas.

### Fluxo de uma requisição

```text
HTTP Request
    ↓
Controller (Api)
    ↓
Service / caso de uso (Application)
    ↓
Interface de repositório (Domain)
    ↓
Implementação EF Core (Infrastructure)
    ↓
MySQL
```

---

## Domínio

### Entidades

| Entidade | Responsabilidade |
|---|---|
| `Customer` | Dados do cliente: nome, email e telefone. Mantém a coleção de agendamentos. |
| `Professional` | Dados do profissional: nome, email e telefone. O telefone chega ao construtor já normalizado (`+5567999999999`). Possui `DeletedAt` (exclusão lógica); ao ser desativado, email e telefone são anonimizados. |
| `Service` | Catálogo de serviços, com nome e descrição. Não guarda preço nem duração fixos. |
| `ProfessionalServiceOffering` | Associação entre profissional e serviço. Guarda o preço e a duração praticados por aquele profissional. |
| `OpeningHours` | Bloco semanal de funcionamento de um profissional, identificado por dia da semana, horário inicial e horário final. Um dia pode ter vários blocos, por exemplo, antes e depois do almoço. |
| `SchedulingHours` | Agendamento de um cliente para uma oferta específica, com início e fim representados por `DateTimeOffset`. Também guarda `ProfessionalId` para permitir o índice composto configurado no EF Core. Possui `CanceledAt` e `CancellationReason`: um agendamento cancelado é mantido no banco. |

`SchedulingHours` referencia `ProfessionalServiceOffering`, e não diretamente `Service`, porque a oferta define o preço e a duração aplicáveis àquele profissional. O modelo atual ainda não salva um snapshot do preço ou da duração no momento do agendamento. Portanto, alterar uma oferta no futuro pode afetar os dados consultados por meio dessa relação.

### Regras de domínio presentes no código

- `Professional` e `Customer`: nome entre 3 e 60 caracteres e email entre 5 e 60 caracteres.
- `Professional` e `Customer`: telefone aceito somente como celular brasileiro já normalizado: `+55`, DDD (dois dígitos de 1 a 9) e 9 dígitos começando com `9`. Telefone fixo não é aceito.
- `Service`: nome entre 3 e 60 caracteres e descrição entre 5 e 100 caracteres, validados na criação e na edição (`Update`). O nome é único.
- `ProfessionalServiceOffering`: preço entre `0.01` e `9999.99` e duração maior que zero.
- `OpeningHours`: horário final deve ser posterior ao horário inicial.
- `SchedulingHours`: instante final deve ser posterior ao instante inicial. `Cancel` registra o instante e o motivo, e recusa cancelar um agendamento já cancelado.
- `Professional.Deactivate`: só aceita profissional persistido (`Id > 0`) e ainda ativo; define `DeletedAt` e anonimiza email e telefone.
- Relacionamentos obrigatórios são verificados contra referências nulas nos construtores correspondentes.
- Email e telefone de `Professional` possuem índices únicos no banco.

As validações de formato também podem ocorrer na API. Por exemplo, `ProfessionalRequest` utiliza `[EmailAddress]` para o email e `[BrazilianPhone]` para o telefone, que confere os caracteres permitidos e aplica a mesma regra do domínio ao valor normalizado. As regras da entidade e as validações do DTO não são exatamente a mesma camada de validação.

---

## Disponibilidade e datas

A modelagem separa três conceitos de tempo:

| Tipo | Uso no projeto | Exemplo |
|---|---|---|
| `DateOnly` | Data consultada para encontrar horários | `2026-11-10` |
| `TimeOnly` | Horários recorrentes de funcionamento e horários apresentados ao cliente | `08:00` |
| `DateTimeOffset` | Instantes reais de início e fim de um agendamento | `2026-11-10T09:30:00-04:00` |

`OpeningHours` usa `DayOfWeek`, `TimeOnly` e `TimeOnly`: representa uma regra semanal, não uma data específica. `SchedulingHours` usa `DateTimeOffset` porque representa um compromisso que ocorre em um dia e instante determinados.

### `DateTimeProvider`

A abstração `IDateTimeProvider`, implementada por `DateTimeProvider`, centraliza operações de data e fuso horário. O fuso configurado atualmente é `America/Campo_Grande`, com fallback para o identificador Windows `Central Brazilian Standard Time`.

Os métodos disponíveis são:

- `GetCurrentInstant()`: obtém o instante atual em UTC por meio de `TimeProvider`.
- `GetUtcRangeForLocalDay(DateOnly)`: converte o início do dia local e o início do dia seguinte para formar o intervalo UTC daquele dia.
- `ConvertLocalToUtc(DateOnly, TimeOnly)`: combina uma data e um horário local e converte o resultado para UTC.
- `ConvertUtcToLocalTime(DateTimeOffset)`: converte um instante UTC para o fuso da barbearia e retorna somente a parte de horário (`TimeOnly`).

O banco MySQL recebe `DateTimeOffset` como `datetime(6)` nas migrations atuais. Esse tipo SQL não preserva o offset/fuso horário. Por isso, a convenção da aplicação deve ser armazenar e comparar os instantes em UTC e converter para o horário local da barbearia na entrada e na apresentação. Essa convenção ainda precisa ser aplicada de forma consistente em todos os fluxos de gravação, que não foram implementados.

### Como o cálculo atual de disponibilidade funciona

O método `AvailableHoursService.GetAvailableSlotsByProfessionalAndDateAsync` recebe o ID do profissional, uma data local (`DateOnly`) e o ID do serviço. Em linhas gerais, ele:

1. Descobre o dia da semana a partir da data consultada.
2. Obtém o intervalo UTC correspondente àquele dia local.
3. Busca os blocos de funcionamento do profissional para aquele dia da semana.
4. Busca os agendamentos encontrados no intervalo consultado.
5. Consulta a duração da oferta daquele serviço para aquele profissional.
6. Percorre cada bloco de funcionamento e gera intervalos cuja duração é igual à duração do serviço.
7. Desconsidera os intervalos que se sobrepõem aos agendamentos retornados pela consulta.

A regra de sobreposição usada no cálculo é equivalente a:

```csharp
candidateStart < appointmentEnd && candidateEnd > appointmentStart
```

Isso impede, por exemplo, oferecer `09:00–09:30` quando já existe um atendimento `09:15–09:45`.

**Importante: o cálculo é uma primeira implementação e ainda não deve ser tratado como uma validação definitiva para confirmar agendamentos.** Há limitações no código atual:

- `EfSchedulingHoursRepository` busca os agendamentos não cancelados que se **sobrepõem** ao dia consultado (`StartDate < fim do dia && EndDate > início do dia`), incluindo os que começam no dia anterior e atravessam a meia-noite.
- `AvailableHoursService` compara os intervalos candidatos e os agendamentos como instantes completos em UTC, sem descartar a data.
- A duração do serviço precisa ser maior que zero e menor que 24h; caso contrário, o cálculo retorna `ErrorType.BusinessRule` (`422`). Não há teto fixo além disso: um horário só é oferecido se começar e terminar dentro do bloco de funcionamento, e portanto no mesmo dia.
- `GetCurrentInstant()` existe, mas o cálculo atual não o utiliza para remover horários que já passaram no dia consultado.
- O passo de geração dos horários é a própria duração do serviço. Assim, um serviço de 45 minutos gera opções em intervalos de 45 minutos. Caso a regra desejada seja oferecer horários a cada 15 minutos, por exemplo, o passo precisa ser uma configuração separada da duração do atendimento.
- A consulta de disponibilidade não reserva o horário. A confirmação futura precisará validar novamente o conflito no servidor e tratar requisições concorrentes.
- Os blocos de funcionamento não podem atravessar a meia-noite na validação atual, pois `EndTime` precisa ser maior que `StartTime`.

### Fluxo esperado para criar um agendamento

Quando o caso de uso de criação for implementado, o fluxo deverá validar no servidor:

1. Se o cliente, o profissional e a oferta existem.
2. Se a oferta pertence ao profissional informado.
3. Se o profissional trabalha no dia escolhido e se o atendimento cabe integralmente em um bloco de funcionamento.
4. Se a data e o horário escolhidos ainda estão no futuro, usando o instante atual.
5. Se o intervalo completo do atendimento não se sobrepõe a outro agendamento do profissional.
6. Se a gravação pode ser concluída sem conflito com outra requisição concorrente.

O cliente deverá informar a data e o horário no contexto local da barbearia. O servidor deverá obter a duração a partir de `ProfessionalServiceOffering`, calcular o fim, converter os instantes para UTC e persistir o agendamento. A duração não deve ser aceita como valor confiável enviado pelo cliente.

---

## Persistência

- **ORM:** Entity Framework Core 8.
- **Banco de dados:** MySQL, usando `Pomelo.EntityFrameworkCore.MySql`.
- **Migrations:** `InitialMigration`, `AddUniqueIndexesOnProfessional`, `AddProfessionalSoftDeleteAndAppointmentCancellation`, `AddServiceCatalogConstraints`, `AllowRebookingCanceledAppointments` e `AddCustomerSoftDeleteAndConstraints`.
- **Migration de clientes (`AddCustomerSoftDeleteAndConstraints`):** adiciona `Customers.DeletedAt`, limita nome, email e telefone com `varchar`, cria índices únicos de email e telefone e troca a FK `Appointments → Customers` para `Restrict`. Falha se houver email ou telefone repetido. Aplique com `dotnet ef database update` antes de usar os endpoints de clientes.
- **Migration do catálogo de serviços (`AddServiceCatalogConstraints`):** troca `Services.Name` para `varchar(60)` e `Services.Description` para `varchar(100)` e cria o índice único `IX_Services_Name`. Os valores que já estiverem no banco precisam caber nesses limites e ter nomes distintos (comparados sem diferenciar maiúsculas e acentos); caso contrário, a migration falha. Aplique com `dotnet ef database update`.
- **Aplicar a migration da exclusão lógica:** ela adiciona `Professionals.DeletedAt`, `Appointments.CanceledAt` e `Appointments.CancellationReason` e troca as duas FKs de `Professional` para `Restrict`. Execute `dotnet ef database update` (veja [Configuração e execução](#configuração-e-execução)) antes de usar a API; sem isso, as consultas de profissionais falham porque a coluna `DeletedAt` não existe no banco.
- **Tabelas criadas pela migration inicial:** `Customers`, `Professionals`, `Services`, `OpeningHours`, `ProfessionalOfferings` e `Appointments`.

### Índices de unicidade

- `Professionals`: índices únicos para `Email` e `PhoneNumber`.
- `Customers`: índices únicos para `Email` e `PhoneNumber`.
- `Services`: índice único para `Name`. A coluna usa a collation `utf8mb4_0900_ai_ci`, que ignora maiúsculas e acentos: "Corte", "corte" e "Córte" são considerados o mesmo nome (409).
- `Appointments`: índice único composto por `(ProfessionalId, StartDate, EndDate, ActiveSlot)`. `ActiveSlot` é uma coluna gerada pelo banco: `1` para agendamento ativo e `NULL` para cancelado. Como o índice único aceita vários `NULL`, um cancelado não bloqueia o horário.

O índice de `Appointments` impede que dois agendamentos ativos tenham a mesma combinação de profissional, início e fim. **Ele não impede toda e qualquer sobreposição de intervalos.** A regra de sobreposição exige uma validação própria, além de tratamento de concorrência na gravação.

---

## Exclusão lógica de profissionais

A API não apaga profissionais fisicamente. `DELETE /api/professional/{id}` **desativa** o profissional (exclusão lógica) e a desativação é **permanente: não existe reativação**. O registro permanece no banco para preservar o histórico de agendamentos.

### Anonimização de email e telefone

`Email` e `PhoneNumber` de `Professional` têm índices únicos. Para permitir que o mesmo email e telefone sejam cadastrados novamente depois da desativação, `Professional.Deactivate` **anonimiza** esses dois campos em vez de depender de índices condicionais (o MySQL trata `NULL` como distinto em índices únicos, então um índice composto com `DeletedAt` não garantiria a unicidade entre ativos):

| Campo | Valor após a desativação | Observação |
|---|---|---|
| `Email` | `deleted-{id}@removed.invalid` | O TLD `.invalid` é reservado e nunca resolve. |
| `PhoneNumber` | `000` + `{id}` com 10 dígitos (13 dígitos no total) | Nenhum DDD real começa com `000`, então não colide com números válidos. |
| `Name` | Mantido | Não é único e é necessário para exibir o histórico. |
| `DeletedAt` | Instante UTC da desativação | Também usado pelo filtro global. |

Consequência: os dados de contato originais **não são recuperáveis** depois da desativação. Isso é intencional e coerente com a regra de que a exclusão é permanente.

### Fluxo de desativação

1. `DELETE /api/professional/{id}` sem confirmação:
   - Sem agendamentos futuros: o profissional é desativado (`204`).
   - Com agendamentos futuros: nada é alterado e a API retorna `422` informando a quantidade de agendamentos que serão cancelados.
2. `DELETE /api/professional/{id}?confirm=true`: cancela automaticamente os agendamentos futuros (`CancellationReason.ProfessionalDeactivated`), anonimiza e desativa o profissional na **mesma transação** (`204`).
3. Um profissional já desativado retorna `404`, pois o filtro global o oculta.

"Futuro" significa `StartDate > agora` (instante obtido por `IDateTimeProvider.GetCurrentInstant()`). Um atendimento já iniciado e ainda em andamento **não** é cancelado.

Os agendamentos cancelados **não são apagados**: recebem `CanceledAt` e `CancellationReason`. As consultas de disponibilidade ignoram agendamentos cancelados. Não há envio de aviso ao cliente nesta etapa; o motivo persistido permite implementar esse aviso (SMS ou email) no futuro.

### Filtro global e integridade referencial

- `Professional` possui um filtro global (`DeletedAt == null`): `GetById` e `GetAll` não retornam desativados. Para consultar histórico, use `IgnoreQueryFilters()`.
- `Professional` é o lado obrigatório de `OpeningHours` e `ProfessionalServiceOffering`. O EF registra o aviso `10622` na inicialização (filtro global em relação obrigatória). Na prática, consultas que fazem `Include` de `Professional` não retornam registros de profissionais desativados, então a disponibilidade de um desativado é uma lista vazia, sem erro.
- As FKs `OpeningHours → Professionals` e `ProfessionalOfferings → Professionals` usam `Restrict`: a exclusão física de um profissional com horários ou ofertas é recusada pelo banco.
- As demais FKs continuam com `Cascade` (`ProfessionalOfferings → Services`, `Appointments → ProfessionalOfferings`); `Appointments → Customers` usa `Restrict`. **Risco conhecido:** excluir fisicamente um `Service` apaga agendamentos em cascata. Hoje não há endpoints para isso (o catálogo de serviços foi criado sem exclusão justamente por esse motivo). Quando existirem, será necessária uma decisão específica, considerando que o profissional deve ser avisado e que o horário deixa de ficar ocupado.
- O erro de FK do MySQL (código `1451`) ainda não é mapeado para `Result`/422. Se for implementado, deve ser registrado em log.

---

## API

As rotas dos controllers atuais são `/api/professional`, `/api/service` e `/api/customer` (o roteamento do ASP.NET Core não diferencia maiúsculas de minúsculas).

### Profissionais

| Método | Rota | Descrição | Respostas documentadas |
|---|---|---|---|
| `GET` | `/api/professional` | Lista os profissionais | `200` |
| `GET` | `/api/professional/{id}` | Busca um profissional por ID | `200`, `400`, `404` |
| `POST` | `/api/professional` | Cadastra um profissional | `201`, `400`, `409` |
| `DELETE` | `/api/professional/{id}?confirm=false` | Desativa um profissional (exclusão lógica permanente). Com agendamentos futuros, exige `confirm=true`; veja [Exclusão lógica de profissionais](#exclusão-lógica-de-profissionais) | `204`, `400`, `404`, `422` |

O corpo do `POST` recebe `name`, `email` e `phoneNumber`. A resposta de profissional contém `id`, `name` e `email`.

`phoneNumber` deve ser um celular brasileiro, com ou sem `+55`. São aceitos dígitos, espaços, parênteses, ponto, hífen e um `+` no início. O valor é salvo como `+5567999999999`.

Exemplo de corpo:

```json
{
  "name": "Ana Souza",
  "email": "ana@email.com",
  "phoneNumber": "(67) 99999-9999"
}
```

### Clientes

| Método | Rota | Descrição | Respostas documentadas |
|---|---|---|---|
| `GET` | `/api/customer` | Lista os clientes, ordenados por nome | `200` |
| `GET` | `/api/customer/{id}` | Busca um cliente por ID | `200`, `400`, `404` |
| `POST` | `/api/customer` | Cadastra um cliente | `201`, `400`, `409` |
| `PUT` | `/api/customer/{id}` | Substitui nome, email e telefone | `200`, `400`, `404`, `409` |
| `DELETE` | `/api/customer/{id}?confirm=false` | Desativa o cliente | `204`, `400`, `404`, `422` |

Corpo e resposta seguem o mesmo formato de profissionais. A desativação também: é permanente, anonimiza email e telefone, mantém o nome e, havendo agendamentos futuros, exige `confirm=true` para cancelá-los (`CancellationReason.CustomerDeactivated`).

### Serviços (catálogo)

| Método | Rota | Descrição | Respostas documentadas |
|---|---|---|---|
| `GET` | `/api/service` | Lista os serviços, ordenados por nome | `200` |
| `GET` | `/api/service/{id}` | Busca um serviço por ID | `200`, `400`, `404` |
| `POST` | `/api/service` | Cadastra um serviço | `201`, `400`, `409` |
| `PUT` | `/api/service/{id}` | Substitui nome e descrição do serviço (ambos obrigatórios) | `200`, `400`, `404`, `409` |

O corpo do `POST` e do `PUT` recebe `name` (3 a 60 caracteres) e `description` (5 a 100 caracteres). A resposta contém `id`, `name` e `description`. Nome repetido, inclusive com diferença só de maiúsculas ou acentos, retorna `409`. Não existe `DELETE`: a política de exclusão de `Service` ainda está pendente (veja [Filtro global e integridade referencial](#filtro-global-e-integridade-referencial)). O serviço não guarda preço nem duração; esses dados ficam na oferta de cada profissional.

```json
{
  "name": "Corte",
  "description": "Corte masculino com tesoura e máquina"
}
```

A documentação das respostas acima reflete os atributos `ProducesResponseType` do controller. Erros inesperados ainda podem resultar em `500` pelo middleware global.

### Padrão de retorno e tratamento de erros

Os services usam `Result` e `Result<T>` para representar sucesso ou falha sem exigir exceções para resultados esperados. O `Result<T>` disponibiliza `Value` em caso de sucesso e `Error` em caso de falha.

O `ErrorType` (singular) possui os seguintes mapeamentos na API:

| `ErrorType` | HTTP | Significado |
|---|---:|---|
| `InvalidEntry` | `400` | Entrada inválida |
| `NotFound` | `404` | Recurso não encontrado |
| `Conflict` | `409` | Conflito, como email ou telefone já cadastrado |
| `BusinessRule` | `422` | Violação de regra de negócio |

O middleware global também trata exceções não convertidas em `Result`:

| Exceção | HTTP |
|---|---:|
| `InvalidInputException` | `400` |
| `NotFoundException` | `404` |
| `BusinessException` | `422` |
| Exceção inesperada | `500` |

As respostas seguem `ProblemDetails` ou `ValidationProblemDetails`, com propriedades como `status`, `title`, `detail`, `instance` e `traceId`. O middleware atual não inclui `stackTrace` na resposta.

No cadastro de profissional, uma violação de índice único do MySQL (código `1062`) é convertida pelo repositório em `UniqueConstraintViolationException`. O service captura essa exceção e retorna `ErrorType.Conflict`, que o controller transforma em HTTP `409`.

---

## Stack

| Categoria | Tecnologias |
|---|---|
| Linguagem e runtime | C# / .NET 8 |
| API | ASP.NET Core Web API |
| ORM | Entity Framework Core 8 |
| Banco de dados | MySQL |
| Provider EF Core | Pomelo.EntityFrameworkCore.MySql 8 |
| Documentação | Swagger / OpenAPI — Swashbuckle |
| Testes | xUnit + Moq |
| Controle de versão | Git / GitHub |

---

## Status atual e pendências técnicas

### Já presente

- [x] Entidades de domínio, exceções e interfaces de repositório.
- [x] `AppDbContext`, migrations e índices configurados.
- [x] Registro de repositórios, services e `DateTimeProvider` no container de DI.
- [x] Implementações EF Core dos repositórios.
- [x] Cálculo inicial de disponibilidade em `AvailableHoursService`.
- [x] Controller, DTOs e tratamento de erros de `Professional`.
- [x] Controller, DTOs e casos de uso do catálogo de serviços (`Service`), sem exclusão.
- [x] Testes unitários de domínio e de aplicação.
- [x] Normalização e validação de telefone celular brasileiro.

### Próximas implementações

- [ ] Criar controllers e DTOs para ofertas e horários de funcionamento.
- [ ] Expor o endpoint de consulta de horários disponíveis.
- [x] Corrigir a busca de agendamentos por sobreposição e comparar intervalos completos, sem descartar a data.
- [ ] Filtrar horários que já passaram.
- [ ] Implementar criação de agendamentos com validação e proteção contra concorrência.
- [ ] Implementar remarcação e cancelamento solicitado (o cancelamento automático por desativação já existe).
- [x] Liberar o horário de agendamentos cancelados no índice único (coluna gerada `ActiveSlot`).
- [ ] Na criação de agendamentos, travar o profissional na transação e validar sobreposição; usar a mesma trava na desativação.
- [ ] Proteger a desativação contra a criação concorrente de agendamentos entre a consulta de agendamentos futuros e a gravação (a criação de agendamentos ainda não existe).
- [ ] Decidir a política de exclusão de `Service` (hoje `Cascade`).
- [ ] Enviar aviso ao cliente (SMS ou email) em cancelamentos automáticos.
- [ ] Definir como preservar o preço e a duração contratados quando uma oferta mudar.
- [ ] Implementar histórico de movimentação.
- [ ] Implementar autenticação e autorização.

### Inconsistências e pontos de manutenção identificados

- `SchedulingHoursService` recebe `IOpeningHoursService` no construtor, mas o campo injetado não é utilizado no código atual.

### Bugs corrigidos no cálculo de disponibilidade

Estes bugs foram documentados em testes com `Skip` e depois corrigidos. Os testes de regressão ficam no fim de `AvailableHoursServiceTests` e usam `Timeout`, para que a suíte falhe em vez de travar se o problema voltar.

1. **`TimeOnly.Add` dava a volta à meia-noite** (`AvailableHoursService`). Em um bloco 20:00-23:00 com serviço de 4h, `20:00 + 4h = 00:00` passava na condição `<= 23:00`, gerando slots fora do bloco e um laço que **nunca terminava**. Correção: a geração dos slots usa `TimeSpan` (`início + duração <= fim do bloco`).
2. **Duração de 24h causava laço infinito.** Correção: o `AvailableHoursService` recusa duração `<= 0` ou `>= 24h` com `ErrorType.BusinessRule`.
3. **Agendamentos que atravessam a meia-noite eram ignorados** (`EfSchedulingHoursRepository`), porque a consulta filtrava só por `StartDate` dentro do dia. Correção: a consulta usa sobreposição (`StartDate < fim do dia && EndDate > início do dia`). Não há teste automatizado, porque exige banco e não existe projeto de testes de infraestrutura; o SQL gerado foi conferido com `ToQueryString()`.

---

## Configuração e execução

### Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- MySQL em execução e acessível.
- Ferramenta `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef
```

### 1. Clone o projeto

```bash
git clone https://github.com/gabriel-biagi/BarberWeb.git
cd BarberWeb
```

### 2. Configure a connection string com User Secrets

O projeto `BarberWeb.Api` já possui `UserSecretsId`. Configure a conexão sem colocar a senha no `appsettings.json`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=BarberWebDB;Uid=root;Pwd=suasenha" --project src/BarberWeb.Api
```

O MySQL precisa estar acessível durante a inicialização, pois `Program.cs` utiliza `ServerVersion.AutoDetect` para configurar o provider.

### 3. Aplique as migrations

```bash
dotnet ef database update --project src/BarberWeb.Infrastructure --startup-project src/BarberWeb.Api
```

### 4. Execute a API

```bash
dotnet run --project src/BarberWeb.Api --launch-profile https
```

No ambiente Development, o Swagger fica disponível em `https://localhost:7250/swagger`. O perfil HTTP utiliza `http://localhost:5081/swagger`.

### 5. Execute os testes

Na raiz da solução:

```bash
dotnet test
```

---

## Objetivo do projeto

Projeto de estudo pessoal desenvolvido para praticar modelagem de domínio e construção de uma API em camadas. O foco inclui injeção de dependência, Entity Framework Core, relacionamentos, índices e constraints, regras de negócio, tratamento de erros com `Result`, testes automatizados e, principalmente, lógica de disponibilidade e consistência de agendamentos.

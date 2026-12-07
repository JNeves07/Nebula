<div align="center">

# 🌌 Nebula

**Plataforma modular de vida acadêmica, do primeiro login à entrega do trabalho de conclusão.**

[![CI](https://github.com/JNeves07/Nebula/actions/workflows/ci.yml/badge.svg)](https://github.com/JNeves07/Nebula/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![license](https://img.shields.io/badge/licen%C3%A7a-MIT-2ea44f)](LICENSE)
[![testes](https://img.shields.io/badge/testes-53%20verdes-success)](#testes)
[![site](https://img.shields.io/badge/site-jneves07.github.io%2FNebula-4169E1)](https://jneves07.github.io/Nebula/)

**🌐 Apresentação do projeto:** <https://jneves07.github.io/Nebula/>

</div>

---

## O problema

A rotina de um estudante universitário vive espalhada: um sistema para matrícula,
outro para notas, uma planilha para prazos, um grupo de mensagens para o trabalho
em equipe, um mural para vender o livro usado e uma pilha de e-mails para a
entrega do TCC. Cada ferramenta enxerga um pedaço da mesma pessoa.

O **Nebula** parte de outra premissa: **um único contexto de identidade** e seis
módulos que conversam entre si. O mesmo aluno que se matricula em Estruturas de
Dados é o que entra no grupo de estudos, reserva o livro de Cálculo, cria a
proposta do projeto final, acompanha a revisão do relatório e vê tudo isso
resumido em um painel.

É um **monólito modular** em .NET 10: simples de executar como um processo,
organizado para que cada módulo possa evoluir (ou sair) sem arrastar os outros.

## Arquitetura

```mermaid
flowchart TB
    subgraph Cliente
        UI[Web / Mobile / cURL]
    end

    subgraph API["Nebula.Api"]
        MW[ExceptionHandlingMiddleware]
        JWT[Autenticação JWT + Policies]
        SW[Swagger / OpenAPI]
    end

    subgraph APP["Nebula.Application"]
        DASH[DashboardService]
        S1[IdentityService]
        S2[AcademicService]
        S3[MarketplaceService]
        S4[StudyGroupService]
        S5[EvaluationService]
        S6[AgendaService]
    end

    subgraph DOMAIN["Nebula.Domain"]
        D1[Identidade]
        D2[Acadêmico]
        D3[Marketplace]
        D4[Grupos]
        D5[Avaliação]
        D6[Agenda]
    end

    subgraph INFRA["Nebula.Infrastructure"]
        EF[(EF Core + SQLite)]
        SEC[PBKDF2 + JWT]
        SEED[DbSeeder]
    end

    UI --> API
    API --> APP
    APP --> DOMAIN
    APP --> INFRA
    INFRA --> EF
    S1 --> SEC
    DASH -.costura.-> S1 & S2 & S3 & S4 & S5 & S6
```

**Regra de dependência:** `Api → Application → Domain` e `Infrastructure → Application`.
O domínio não conhece EF Core, ASP.NET, JWT nem banco de dados. As decisões de
persistência e segurança ficam nas bordas.

## Os seis módulos

| Módulo | Responsabilidade | O que o domínio garante |
| --- | --- | --- |
| **Identidade** | Contas, papéis (`Student`, `Professor`, `Coordinator`, `Admin`), login, refresh token, desativação | E-mail normalizado e único, política de senha forte, refresh token com hash, desativar conta revoga todas as sessões |
| **Acadêmico** | Disciplinas, matrículas, notas e conclusão | Código de disciplina normalizado, nota entre 0 e 10, matrícula única por aluno/disciplina, média ponderada por créditos |
| **Marketplace** | Anúncios de venda, troca e doação de material acadêmico | Venda exige preço positivo; troca e doação não aceitam preço; ninguém reserva o próprio anúncio; só vendedor ou comprador concluem/cancelam |
| **Grupos** | Grupos de estudo com capacidade, modalidade e encontros | Dono entra automaticamente e não pode sair, capacidade é limite rígido, grupo presencial exige local |
| **Avaliação** | Propostas de projeto, orientador, relatórios com revisão e auditoria | Proposta só é aprovada após submissão e orientador; relatório segue rascunho → submetido → em análise → aprovado/ajustes/rejeitado; máximo de 3 tentativas; comentários internos invisíveis ao aluno |
| **Agenda** | Tarefas pessoais com prioridade, prazo e categoria | Título mínimo, conclusão idempotente (não conclui duas vezes), detecção de atraso, reabertura limpa |

O **Dashboard** não é um sétimo módulo: é a camada que lê os seis contextos e
devolve uma visão única: matrículas ativas, média ponderada, tarefas do dia,
grupos, anúncios e relatórios pendentes.

## Stack

- **.NET 10 / C# 14**: minimal hosting, `ProblemDetails`, OpenAPI
- **ASP.NET Core**: controllers REST, políticas de autorização por papel
- **EF Core 10 + SQLite**: banco local pronto para rodar, com `DateTimeOffset` serializado de forma ordenável
- **JWT Bearer**: access token curto + refresh token rotativo persistido com hash
- **PBKDF2-SHA256**: 100 000 iterações, salt aleatório, comparação em tempo constante
- **xUnit**: testes de domínio + integração ponta a ponta com `WebApplicationFactory`
- **Docker**: imagem multi-stage, usuário sem privilégios e `docker-compose` com volume persistente

## Como rodar

### Desenvolvimento local

```bash
git clone https://github.com/JNeves07/Nebula.git
cd Nebula
dotnet run --project src/Nebula.Api
```

No ambiente `Development`, a API sobe em `http://localhost:5080`, cria o banco
`nebula.db` e popula o ambiente de demonstração. Swagger e seed ficam ligados.

- Swagger: <http://localhost:5080/swagger>
- Health check: <http://localhost:5080/health>
- Senha das contas de demonstração: `Nebula@123`

### Docker com configuração segura

Copie o exemplo e gere segredos próprios:

```bash
cp .env.example .env
python -c "import secrets; print(secrets.token_urlsafe(48))"
```

Preencha `JWT_KEY` e `SEED_DEMO_PASSWORD` com valores distintos. Depois:

```bash
docker compose up --build -d
docker compose ps
curl -fsS http://127.0.0.1:8080/health
```

A API escuta apenas em `127.0.0.1:8080`, e o banco fica no volume
`nebula-data`. O container roda sem privilégios, com sistema de arquivos
somente leitura, `cap_drop: ALL`, `no-new-privileges`, limites de memória e de
processos. Seed e Swagger ficam desligados por padrão em produção.

Passo a passo de operação, backup, HTTPS e túnel em [DEPLOY.md](DEPLOY.md).

### Variáveis de ambiente

| Variável | Padrão em produção | Uso |
| --- | --- | --- |
| `JWT_KEY` | obrigatória | Chave HMAC do access token, com pelo menos 32 bytes |
| `SEED_DEMO_PASSWORD` | vazia | Senha das contas fictícias, obrigatória se o seed estiver ligado e com 12 ou mais caracteres em produção |
| `SWAGGER_ENABLED` | `false` | Expõe a documentação OpenAPI |
| `SEED_ENABLED` | `false` | Cria contas e dados de demonstração apenas em banco vazio |
| `REQUIRE_HTTPS` | `true` | Exige `X-Forwarded-Proto: https` e envia HSTS; `/health` fica isento para o healthcheck local |
| `Cors__AllowedOrigins__0` | vazio | Origem liberada para o front (por ?ndice ou valores separados por v?rgula) |
| `Security__TrustAllForwardedHeaders` | `false` | Confia em `X-Forwarded-*` de qualquer proxy; use apenas quando a API estiver acess?vel somente por um ingress/proxy confi?vel (ex.: Azure Container Apps) |<div align="center">

# 🌌 Nebula

**Plataforma modular de vida acadêmica, do primeiro login à entrega do trabalho de conclusão.**

[![CI](https://github.com/JNeves07/Nebula/actions/workflows/ci.yml/badge.svg)](https://github.com/JNeves07/Nebula/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![license](https://img.shields.io/badge/licen%C3%A7a-MIT-2ea44f)](LICENSE)
[![testes](https://img.shields.io/badge/testes-53%20verdes-success)](#testes)
[![site](https://img.shields.io/badge/site-jneves07.github.io%2FNebula-4169E1)](https://jneves07.github.io/Nebula/)

**🌐 Apresentação do projeto:** <https://jneves07.github.io/Nebula/>

</div>

---

## O problema

A rotina de um estudante universitário vive espalhada: um sistema para matrícula,
outro para notas, uma planilha para prazos, um grupo de mensagens para o trabalho
em equipe, um mural para vender o livro usado e uma pilha de e-mails para a
entrega do TCC. Cada ferramenta enxerga um pedaço da mesma pessoa.

O **Nebula** parte de outra premissa: **um único contexto de identidade** e seis
módulos que conversam entre si. O mesmo aluno que se matricula em Estruturas de
Dados é o que entra no grupo de estudos, reserva o livro de Cálculo, cria a
proposta do projeto final, acompanha a revisão do relatório e vê tudo isso
resumido em um painel.

É um **monólito modular** em .NET 10: simples de executar como um processo,
organizado para que cada módulo possa evoluir (ou sair) sem arrastar os outros.

## Arquitetura

```mermaid
flowchart TB
    subgraph Cliente
        UI[Web / Mobile / cURL]
    end

    subgraph API["Nebula.Api"]
        MW[ExceptionHandlingMiddleware]
        JWT[Autenticação JWT + Policies]
        SW[Swagger / OpenAPI]
    end

    subgraph APP["Nebula.Application"]
        DASH[DashboardService]
        S1[IdentityService]
        S2[AcademicService]
        S3[MarketplaceService]
        S4[StudyGroupService]
        S5[EvaluationService]
        S6[AgendaService]
    end

    subgraph DOMAIN["Nebula.Domain"]
        D1[Identidade]
        D2[Acadêmico]
        D3[Marketplace]
        D4[Grupos]
        D5[Avaliação]
        D6[Agenda]
    end

    subgraph INFRA["Nebula.Infrastructure"]
        EF[(EF Core + SQLite)]
        SEC[PBKDF2 + JWT]
        SEED[DbSeeder]
    end

    UI --> API
    API --> APP
    APP --> DOMAIN
    APP --> INFRA
    INFRA --> EF
    S1 --> SEC
    DASH -.costura.-> S1 & S2 & S3 & S4 & S5 & S6
```

**Regra de dependência:** `Api → Application → Domain` e `Infrastructure → Application`.
O domínio não conhece EF Core, ASP.NET, JWT nem banco de dados. As decisões de
persistência e segurança ficam nas bordas.

## Os seis módulos

| Módulo | Responsabilidade | O que o domínio garante |
| --- | --- | --- |
| **Identidade** | Contas, papéis (`Student`, `Professor`, `Coordinator`, `Admin`), login, refresh token, desativação | E-mail normalizado e único, política de senha forte, refresh token com hash, desativar conta revoga todas as sessões |
| **Acadêmico** | Disciplinas, matrículas, notas e conclusão | Código de disciplina normalizado, nota entre 0 e 10, matrícula única por aluno/disciplina, média ponderada por créditos |
| **Marketplace** | Anúncios de venda, troca e doação de material acadêmico | Venda exige preço positivo; troca e doação não aceitam preço; ninguém reserva o próprio anúncio; só vendedor ou comprador concluem/cancelam |
| **Grupos** | Grupos de estudo com capacidade, modalidade e encontros | Dono entra automaticamente e não pode sair, capacidade é limite rígido, grupo presencial exige local |
| **Avaliação** | Propostas de projeto, orientador, relatórios com revisão e auditoria | Proposta só é aprovada após submissão e orientador; relatório segue rascunho → submetido → em análise → aprovado/ajustes/rejeitado; máximo de 3 tentativas; comentários internos invisíveis ao aluno |
| **Agenda** | Tarefas pessoais com prioridade, prazo e categoria | Título mínimo, conclusão idempotente (não conclui duas vezes), detecção de atraso, reabertura limpa |

O **Dashboard** não é um sétimo módulo: é a camada que lê os seis contextos e
devolve uma visão única: matrículas ativas, média ponderada, tarefas do dia,
grupos, anúncios e relatórios pendentes.

## Stack

- **.NET 10 / C# 14**: minimal hosting, `ProblemDetails`, OpenAPI
- **ASP.NET Core**: controllers REST, políticas de autorização por papel
- **EF Core 10 + SQLite**: banco local pronto para rodar, com `DateTimeOffset` serializado de forma ordenável
- **JWT Bearer**: access token curto + refresh token rotativo persistido com hash
- **PBKDF2-SHA256**: 100 000 iterações, salt aleatório, comparação em tempo constante
- **xUnit**: testes de domínio + integração ponta a ponta com `WebApplicationFactory`
- **Docker**: imagem multi-stage, usuário sem privilégios e `docker-compose` com volume persistente

## Como rodar

### Desenvolvimento local

```bash
git clone https://github.com/JNeves07/Nebula.git
cd Nebula
dotnet run --project src/Nebula.Api
```

No ambiente `Development`, a API sobe em `http://localhost:5080`, cria o banco
`nebula.db` e popula o ambiente de demonstração. Swagger e seed ficam ligados.

- Swagger: <http://localhost:5080/swagger>
- Health check: <http://localhost:5080/health>
- Senha das contas de demonstração: `Nebula@123`

### Docker com configuração segura

Copie o exemplo e gere segredos próprios:

```bash
cp .env.example .env
python -c "import secrets; print(secrets.token_urlsafe(48))"
```

Preencha `JWT_KEY` e `SEED_DEMO_PASSWORD` com valores distintos. Depois:

```bash
docker compose up --build -d
docker compose ps
curl -fsS http://127.0.0.1:8080/health
```

A API escuta apenas em `127.0.0.1:8080`, e o banco fica no volume
`nebula-data`. O container roda sem privilégios, com sistema de arquivos
somente leitura, `cap_drop: ALL`, `no-new-privileges`, limites de memória e de
processos. Seed e Swagger ficam desligados por padrão em produção.

Passo a passo de operação, backup, HTTPS e túnel em [DEPLOY.md](DEPLOY.md).

### Variáveis de ambiente

| Variável | Padrão em produção | Uso |
| --- | --- | --- |
| `JWT_KEY` | obrigatória | Chave HMAC do access token, com pelo menos 32 bytes |
| `SEED_DEMO_PASSWORD` | vazia | Senha das contas fictícias, obrigatória se o seed estiver ligado e com 12 ou mais caracteres em produção |
| `SWAGGER_ENABLED` | `false` | Expõe a documentação OpenAPI |
| `SEED_ENABLED` | `false` | Cria contas e dados de demonstração apenas em banco vazio |
| `REQUIRE_HTTPS` | `true` | Exige `X-Forwarded-Proto: https` e envia HSTS; `/health` fica isento para o healthcheck local |
| `Cors__AllowedOrigins__0` | vazio | Origem liberada para o front, repetível por índice |

### Publicação com HTTPS

O caminho mais rápido para demonstrar a API completa é um Quick Tunnel do
Cloudflare, que termina o TLS e encaminha para o container local:

```bash
cloudflared tunnel --url http://127.0.0.1:8080 --no-autoupdate
```

O Cloudflare envia `X-Forwarded-Proto: https`. Com a configura??o padr?o, a API
confia nesse cabe?alho apenas para loopback e redes privadas locais, com limite
de um salto. Em Azure Container Apps, o template ativa
`Security__TrustAllForwardedHeaders=true` porque a API fica atr?s do ingress
gerenciado. A URL `https://*.trycloudflare.com` ? tempor?ria e muda a cada
rein?cio, ent?o n?o deve ser fixada no reposit?rio. Para um dom?nio est?vel,
use Azure Container Apps (ver `deploy/azure/README.md`) ou um t?nel/proxy
nomeado com certificado.

Com `REQUIRE_HTTPS=true`, chamadas sem TLS recebem `400 https_required`, e as
respostas HTTPS incluem `Strict-Transport-Security`.

## Contas de demonstração

A senha vem de `SEED_DEMO_PASSWORD`. No ambiente local de desenvolvimento, o
valor padrão é `Nebula@123`.

| E-mail | Papel |
| --- | --- |
| `aluno@nebula.dev` | Aluno |
| `aluna@nebula.dev` | Aluna |
| `professor@nebula.dev` | Professor |
| `coordenacao@nebula.dev` | Coordenação |
| `admin@nebula.dev` | Administrador |

> Os dados de demonstração são fictícios e servem apenas para explorar os fluxos.
> Em produção, mantenha o seed desligado e não use estas contas com dados reais.

## API em 30 segundos

```bash
# 1. Autenticar (a senha local é Nebula@123)
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"aluno@nebula.dev","password":"Nebula@123"}' \
  | jq -r .accessToken)

# 2. Ver o painel que costura os seis contextos
curl -s http://localhost:5080/api/dashboard \
  -H "Authorization: Bearer $TOKEN" | jq
```

### Endpoints principais

| Grupo | Rotas |
| --- | --- |
| Autenticação | `POST /api/auth/register` · `POST /api/auth/login` · `POST /api/auth/refresh` · `POST /api/auth/logout` · `GET /api/auth/me` |
| Administração | `PATCH /api/auth/accounts/{id}/role` · `POST /api/auth/accounts/{id}/deactivate` |
| Acadêmico | `GET/POST /api/academic/courses` · `POST /api/academic/enrollments` · `GET /api/academic/enrollments/me` · `POST /api/academic/enrollments/{id}/grade` · `POST /api/academic/enrollments/{id}/complete` · `GET /api/academic/summary` |
| Marketplace | `GET/POST /api/marketplace/listings` · `GET /api/marketplace/listings/mine` · `PATCH /api/marketplace/listings/{id}` · `POST .../reserve` · `POST .../complete` · `POST .../cancel` |
| Grupos | `GET/POST /api/groups` · `GET /api/groups/mine` · `GET /api/groups/{id}` · `POST /api/groups/{id}/join` · `POST /api/groups/{id}/leave` |
| Avaliação | `POST/GET /api/evaluation/proposals` · `POST .../{id}/submit` · `POST .../{id}/advisor` · `POST .../{id}/approve|reject` · `POST/GET /api/evaluation/reports` · `POST .../{id}/submit` · `POST .../{id}/review/start|changes|approve|reject` · `POST .../{id}/comments` · `GET /api/evaluation/audit` |
| Agenda | `GET/POST /api/agenda/tasks` · `PUT/DELETE /api/agenda/tasks/{id}` · `POST .../complete` · `POST .../reopen` · `GET /api/agenda/stats` |
| Painel | `GET /api/dashboard` |

Erros seguem o padrão **ProblemDetails** (`application/problem+json`) com um
código estável (`invalid_credentials`, `already_enrolled`, `max_attempts`,
`listing_unavailable`, `https_required`, …) para o cliente reagir sem depender
do texto da mensagem.

## Segurança

- **JWT de vida curta** com validação de conta ativa a cada requisição. Desativar
  uma conta invalida o access token imediatamente.
- **Refresh token rotativo** persistido apenas como hash SHA-256. Reuso de token
  antigo é rejeitado, e o logout revoga a sessão.
- **PBKDF2-SHA256** com 100 000 iterações, salt aleatório e comparação em tempo
  constante. O login executa um hash fictício quando o e-mail não existe para
  equalizar o tempo de resposta.
- **Rate limiting** global de 240 requisições por minuto e política `auth` de 20
  por minuto para registro, login, refresh e logout.
- **HTTPS obrigatório** em produção, com HSTS de 30 dias e resposta
  `400 https_required` para chamadas sem TLS.
- **Cabeçalhos de segurança** em todas as respostas: `nosniff`, `DENY`,
  `no-referrer`, `Permissions-Policy`, COOP, CORP e `Cache-Control: no-store`
  para `/api`.
- **Superfície mínima** em produção: seed e Swagger desligados por padrão, chave
  JWT obrigatória, corpo máximo de 1 MiB e cabeçalho `Server` removido.
- **Container endurecido**: usuário sem privilégios, sistema de arquivos somente
  leitura, `cap_drop: ALL`, `no-new-privileges`, limites de PID e memória.

## Smoke test

O script em `scripts/smoke_api.py` percorre as rotas reais e valida status,
autorização e efeitos colaterais:

```bash
python scripts/smoke_api.py \
  --base-url http://127.0.0.1:8080 \
  --password "$SEED_DEMO_PASSWORD"
```

São 93 requisições em 12 cenários: superfície pública, cabeçalhos, autenticação,
rotação de refresh token, administração de contas, acadêmico, marketplace,
grupos, agenda, avaliação e painel. O script cria dados com sufixo único, então
pode rodar repetidamente contra o mesmo banco.

Use `--rate-limit` para confirmar o bloqueio `429`. Como a cota de autenticação
é de 20 por minuto, execute esse modo contra uma instância recém-iniciada ou
aguarde a janela zerar antes de repetir a suíte completa.

## Testes

```bash
dotnet test Nebula.slnx
```

A suíte cobre dois níveis:

- **Domínio**: invariantes de cada contexto, como política de senha, nota fora do
  intervalo, venda sem preço, capacidade de grupo, limite de tentativas do
  relatório e atraso de tarefa.
- **Integração**: a API real com banco SQLite isolado por teste, cobrindo login,
  dashboard, registro, criação e busca de anúncio, ciclo de tarefa, grupos,
  auditoria, aprovação de relatório, cabeçalhos de segurança, exigência de HTTPS,
  desativação imediata de token e rotação de refresh token.

## Estrutura

```
Nebula/
├─ src/
│  ├─ Nebula.Domain/          # entidades, value objects, invariantes
│  ├─ Nebula.Application/     # DTOs, serviços de caso de uso, abstrações
│  ├─ Nebula.Infrastructure/  # EF Core, configurações, seed, PBKDF2, JWT
│  └─ Nebula.Api/             # controllers, middleware, Program, Swagger
├─ tests/
│  └─ Nebula.Tests/           # domínio + integração
├─ scripts/
│  └─ smoke_api.py            # smoke test de todas as rotas
├─ docs/                      # site do projeto (GitHub Pages)
├─ .env.example
├─ DEPLOY.md                  # operação, Docker e túnel
├─ Dockerfile
├─ docker-compose.yml
└─ Nebula.slnx
```

## Decisões de engenharia

- **Monólito modular em vez de microsserviços.** O produto é pequeno e o custo
  operacional de seis serviços não se paga. Os contextos continuam separados por
  projeto e por agregados. A fronteira está no código, não na rede.
- **SQLite por padrão.** Zero configuração para rodar e testar. O acesso é via EF
  Core; trocar para PostgreSQL/SQL Server é uma decisão de infraestrutura, não de
  domínio.
- **Domínio rico, não anêmico.** As regras que dão errado em produção (nota
  inválida, autoaprovação, excesso de tentativas, vaga estourada) vivem nas
  entidades e são testadas sem banco.
- **Refresh token com hash.** O token em texto puro só existe no cliente; o banco
  guarda o SHA-256. Rotação revoga o anterior a cada renovação.
- **Auditoria no fluxo de avaliação.** Cada decisão de proposta/relatório gera um
  registro consultável pela coordenação.

## Linhagem

O Nebula nasceu de seis experimentos anteriores em C#. As ideias foram
reaproveitadas, mas **o código é novo**: nada foi copiado ou colado:

| Experimento original | Virou |
| --- | --- |
| ToDo2 | **Órbita** → módulo de Agenda |
| Cadastro.NET | **Cifra** → módulo de Identidade |
| Academia.NET | **Campus** → módulo Acadêmico |
| UniApp-StudyHub | **Ágora** → módulos Marketplace e Grupos |
| APOO-Desafio | **Banca** → módulo de Avaliação |
| Desafio-POO-60 | **Forja** → fundamentos de POO dos seis módulos |

## Roadmap

- [ ] Migrations versionadas (hoje o schema é criado por `EnsureCreated`)
- [ ] Paginação e filtros no histórico de auditoria
- [ ] Notificações de prazo e de mudança de status do relatório
- [ ] Front-end consumindo a API
- [ ] Troca de SQLite por PostgreSQL em produção

## Autor

**João Marcelo Neves**, desenvolvedor full-stack, estudante de ADS + Engenharia de Software na UniFacema.

[GitHub](https://github.com/JNeves07) · [Perfil](https://github.com/JNeves07/JNeves07)

---

<div align="center">
<sub>Feito com C# e café. Se este projeto te ajudou a entender monólitos modulares, deixa uma ⭐.</sub>
</div>

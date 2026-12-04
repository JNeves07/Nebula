<div align="center">

# 🌌 Nebula

**Plataforma modular de vida acadêmica — do primeiro login à entrega do trabalho de conclusão.**

[![CI](https://github.com/JNeves07/Nebula/actions/workflows/ci.yml/badge.svg)](https://github.com/JNeves07/Nebula/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![license](https://img.shields.io/badge/licen%C3%A7a-MIT-2ea44f)](LICENSE)
[![testes](https://img.shields.io/badge/testes-47%20verdes-success)](#testes)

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
devolve uma visão única — matrículas ativas, média ponderada, tarefas do dia,
grupos, anúncios e relatórios pendentes.

## Stack

- **.NET 10 / C# 14** — minimal hosting, `ProblemDetails`, OpenAPI
- **ASP.NET Core** — controllers REST, políticas de autorização por papel
- **EF Core 10 + SQLite** — banco local pronto para rodar, com `DateTimeOffset` serializado de forma ordenável
- **JWT Bearer** — access token curto + refresh token rotativo persistido com hash
- **PBKDF2-SHA256** — 100 000 iterações, salt aleatório, comparação em tempo constante
- **xUnit** — testes de domínio + integração ponta a ponta com `WebApplicationFactory`
- **Docker** — imagem multi-stage e `docker-compose` com volume persistente

## Como rodar

### Localmente

```bash
git clone https://github.com/JNeves07/Nebula.git
cd Nebula
dotnet run --project src/Nebula.Api
```

A API sobe em `http://localhost:5080`, cria o banco `nebula.db` e popula um
ambiente de demonstração na primeira execução.

- Swagger: <http://localhost:5080/swagger>
- Health check: <http://localhost:5080/health>

### Docker

```bash
docker compose up --build
```

A API fica em `http://localhost:8080`, com o banco no volume `nebula-data`.
Defina `JWT_KEY` no ambiente para trocar a chave de assinatura.

### Deploy na Render (grátis)

O repositório inclui um [`render.yaml`](render.yaml) pronto para o plano free
da Render. O botão abaixo cria o serviço, gera a chave JWT e configura a URL
HTTPS automaticamente:

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/JNeves07/Nebula)

Depois do deploy a API responde em `https://nebula-jneves.onrender.com`
(ou no subdomínio `*.onrender.com` que a Render atribuir). No plano free a
instância hiberna após inatividade e o SQLite é recriado com os dados de
demonstração a cada reinício.

## Contas de demonstração

Senha para todas: `Nebula@123`

| E-mail | Papel |
| --- | --- |
| `aluno@nebula.dev` | Aluno |
| `aluna@nebula.dev` | Aluna |
| `professor@nebula.dev` | Professor |
| `coordenacao@nebula.dev` | Coordenação |
| `admin@nebula.dev` | Administrador |

> Os dados de demonstração são fictícios e servem apenas para explorar os fluxos.

## API em 30 segundos

```bash
# 1. Autenticar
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
`listing_unavailable`, …) para o cliente reagir sem depender do texto da mensagem.

## Testes

```bash
dotnet test Nebula.slnx
```

A suíte cobre dois níveis:

- **Domínio** — invariantes de cada contexto: política de senha, nota fora do
  intervalo, venda sem preço, capacidade de grupo, limite de tentativas do
  relatório, atraso de tarefa.
- **Integração** — a API real com banco SQLite isolado por teste:
  login → dashboard, registro → `/me`, criação e busca de anúncio, ciclo de
  tarefa, aluno bloqueado na auditoria, professor aprovando relatório.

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
├─ Dockerfile
├─ docker-compose.yml
├─ render.yaml
└─ Nebula.slnx
```

## Decisões de engenharia

- **Monólito modular em vez de microsserviços.** O produto é pequeno e o custo
  operacional de seis serviços não se paga. Os contextos continuam separados por
  projeto e por agregados — a fronteira está no código, não na rede.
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
reaproveitadas, mas **o código é novo** — nada foi copiado ou colado:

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

**João Marcelo Neves** — desenvolvedor full-stack, estudante de ADS + Engenharia de Software na UniFacema.

[GitHub](https://github.com/JNeves07) · [Perfil](https://github.com/JNeves07/JNeves07)

---

<div align="center">
<sub>Feito com C# e café. Se este projeto te ajudou a entender monólitos modulares, deixa uma ⭐.</sub>
</div>

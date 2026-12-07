# Deploy e operação do Nebula

Este documento descreve a execução do container, a validação da API e a
publicação temporária por túnel. O site em `docs/` é publicado pelo GitHub Pages
e não depende da API.

## Pré-requisitos

- Docker Engine ou Docker Desktop com Compose v2
- .NET 10 SDK apenas para rodar testes fora do container
- `cloudflared` para o túnel público
- Python 3.10 ou superior para o smoke test

## 1. Configurar segredos

```bash
cp .env.example .env
python -c "import secrets; print(secrets.token_urlsafe(48))"
```

Preencha o `.env`:

```dotenv
JWT_KEY=<chave-aleatoria-com-32-bytes-ou-mais>
SEED_DEMO_PASSWORD=<senha-forte-com-12-caracteres-ou-mais>
SWAGGER_ENABLED=true
SEED_ENABLED=true
REQUIRE_HTTPS=false
```

Use `REQUIRE_HTTPS=false` apenas enquanto estiver testando a API diretamente em
HTTP em `127.0.0.1`. Atrás de um proxy TLS, use `true`.

O `.env` está no `.gitignore` e não deve ser versionado.

## 2. Subir o container

```bash
docker compose up --build -d
docker compose ps
curl -fsS http://127.0.0.1:8080/health
```

O container escuta em `127.0.0.1:8080`, grava o banco no volume
`nebula-data` e roda com sistema de arquivos somente leitura. O healthcheck usa
`/health`, que não exige TLS.

Se o status ficar em `health: starting`, aguarde o primeiro intervalo de 30
segundos. Para acompanhar:

```bash
docker logs -f nebula-api
```

## 3. Validar todas as rotas

Com a API local em HTTP:

```bash
python scripts/smoke_api.py \
  --base-url http://127.0.0.1:8080 \
  --password "<SEED_DEMO_PASSWORD>"
```

O smoke test cria dados com sufixo único e cobre autenticação, administração,
acadêmico, marketplace, grupos, agenda, avaliação e painel.

Para conferir o bloqueio de taxa:

```bash
python scripts/smoke_api.py \
  --base-url http://127.0.0.1:8080 \
  --password "<SEED_DEMO_PASSWORD>" \
  --rate-limit
```

A cota de autenticação é de 20 requisições por minuto. Rode esse modo contra uma
instância recém-iniciada ou aguarde a janela zerar.

## 4. Publicar com HTTPS (t?nel tempor?rio)

Para demonstra??o r?pida sem dom?nio pr?prio, use um Quick Tunnel do Cloudflare.
Para produ??o com URL est?vel no Azure, veja `deploy/azure/README.md`.

Atrás de um proxy que termina TLS, ajuste o `.env`:

```dotenv
REQUIRE_HTTPS=true
```

Recrie o container:

```bash
docker compose up -d
```

Abra o túnel:

```bash
cloudflared tunnel --url http://127.0.0.1:8080 --no-autoupdate
```

A URL `https://*.trycloudflare.com` aparece no log. Ela muda a cada reinício,
então trate como endereço de demonstração e não grave no repositório.

O Cloudflare envia `X-Forwarded-Proto: https`. A API aceita esse cabeçalho
apenas de loopback e das redes privadas do Docker, com limite de um salto. Sem
TLS, as rotas de API respondem `400 https_required`.

## 5. Operação

### Atualizar a aplicação

```bash
git pull
docker compose up --build -d
```

O volume é preservado. O seed é idempotente e não altera um banco já populado.

### Backup do banco

Pare o container antes de copiar os arquivos do SQLite:

```bash
docker compose stop
docker run --rm \
  -v nebula_nebula-data:/data \
  -v "${PWD}":/backup \
  alpine sh -c "tar czf /backup/nebula-backup.tgz -C /data ."
docker compose start
```

No PowerShell, substitua `${PWD}` pelo caminho absoluto da pasta atual.

### Rotacionar a chave JWT

Troque `JWT_KEY` e recrie o container. Todos os access tokens em circulação são
invalidados; os usuários precisam autenticar novamente.

### Desligar o seed e o Swagger

Em produção, mantenha:

```dotenv
SWAGGER_ENABLED=false
SEED_ENABLED=false
```

O seed só cria dados quando a tabela de contas está vazia. Desligá-lo não apaga
dados existentes.

## Checklist de produção

- [ ] `JWT_KEY` aleatória, com 32 bytes ou mais, diferente da chave de desenvolvimento
- [ ] `SEED_DEMO_PASSWORD` forte e distinta, ou seed desligado
- [ ] `SWAGGER_ENABLED=false`
- [ ] `SEED_ENABLED=false`
- [ ] `REQUIRE_HTTPS=true` atrás de proxy TLS
- [ ] Porta publicada apenas em loopback ou protegida por firewall
- [ ] Volume `nebula-data` com backup testado
- [ ] `docker compose ps` com healthcheck saudável
- [ ] Smoke test aprovado na URL pública
- [ ] Rate limit validado com `429`
- [ ] HSTS presente na resposta HTTPS

## Problemas comuns

**`400 https_required` em chamadas locais.** O `.env` está com
`REQUIRE_HTTPS=true`, mas a chamada foi feita em HTTP direto. Use o túnel HTTPS
ou volte para `false` durante o teste local.

**`429` no login.** A política de autenticação permite 20 requisições por minuto
por IP. Aguarde a janela e evite repetir logins inválidos.

**Container unhealthy.** Confira `docker logs nebula-api`. A causa mais comum é
`JWT_KEY` ausente ou curta, ou senha de seed vazia com `SEED_ENABLED=true`.

**URL do túnel mudou.** O Quick Tunnel gera um endereço novo a cada execução.
Reinicie o `cloudflared` e atualize o cliente. Para endereço estável, use um
túnel nomeado do Cloudflare ou um proxy reverso com domínio próprio.

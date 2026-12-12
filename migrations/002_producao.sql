-- =====================================================================
-- Nebula: Certificados & Comissões (Sprint 2)
-- PostgreSQL 16
-- =====================================================================

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- ---------------------------------------------------------------------
-- Certificados digitais verificáveis
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS "Certificados" (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    usuario_id      UUID NOT NULL REFERENCES "Usuarios"(id) ON DELETE CASCADE,
    curso_id        UUID NOT NULL REFERENCES "Courses"(id) ON DELETE CASCADE,
    codigo_hash     TEXT NOT NULL UNIQUE,
    qr_code_url     TEXT,
    versao          TEXT NOT NULL DEFAULT '1.0',
    emitido_em      TIMESTAMPTZ NOT NULL DEFAULT now(),
    validado_em     TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_certificados_usuario ON "Certificados"(usuario_id);
CREATE INDEX IF NOT EXISTS idx_certificados_curso ON "Certificados"(curso_id);
CREATE INDEX IF NOT EXISTS idx_certificados_hash ON "Certificados"(codigo_hash);

-- ---------------------------------------------------------------------
-- Comissões do marketplace
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS "Comissoes" (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    vendedor_id     UUID NOT NULL REFERENCES "Usuarios"(id) ON DELETE CASCADE,
    listing_id      UUID NOT NULL REFERENCES "Listings"(id) ON DELETE CASCADE,
    valor_venda_cents   INTEGER NOT NULL,
    percentual      NUMERIC(5,2) NOT NULL DEFAULT 10.00,
    valor_comissao_cents INTEGER NOT NULL,
    status          TEXT NOT NULL DEFAULT 'pendente',
    criado_em       TIMESTAMPTZ NOT NULL DEFAULT now(),
    pago_em         TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_comissoes_vendedor ON "Comissoes"(vendedor_id);
CREATE INDEX IF NOT EXISTS idx_comissoes_listing ON "Comissoes"(listing_id);
CREATE INDEX IF NOT EXISTS idx_comissoes_status ON "Comissoes"(status);

-- ---------------------------------------------------------------------
-- Configuração de comissão por categoria
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS "ComissaoConfigs" (
    categoria       TEXT PRIMARY KEY,
    percentual      NUMERIC(5,2) NOT NULL DEFAULT 10.00,
    atualizado_em   TIMESTAMPTZ NOT NULL DEFAULT now()
);

INSERT INTO "ComissaoConfigs" (categoria, percentual) VALUES
    ('livro', 10.00),
    ('apostila', 15.00),
    ('material', 20.00)
ON CONFLICT (categoria) DO NOTHING;

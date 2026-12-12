-- =====================================================================
-- Nebula: Schema de produção (Sprint 1 - Fundação & Paywall)
-- PostgreSQL / SQL Server via EF Core
-- =====================================================================

-- ---------------------------------------------------------------------
-- Usuários (perfis: estudante, professor, coordenador, admin)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Usuarios (
    Id              UUID PRIMARY KEY,
    Email           TEXT NOT NULL UNIQUE,
    Nome            TEXT NOT NULL,
    Papel           TEXT NOT NULL DEFAULT 'estudante',
    Plano           TEXT NOT NULL DEFAULT 'gratuito',
    IsActive        BOOLEAN NOT NULL DEFAULT true,
    CreatedAt       TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_usuarios_email ON Usuarios(Email);

-- ---------------------------------------------------------------------
-- Planos de assinatura
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Planos (
    Id              UUID PRIMARY KEY,
    Codigo          TEXT NOT NULL UNIQUE,
    Nome            TEXT NOT NULL,
    PrecoMensalBRL  NUMERIC(10, 2) NOT NULL,
    LimiteCursosGratuitos INTEGER NOT NULL DEFAULT 1,
    CreatedAt       TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ---------------------------------------------------------------------
-- Assinaturas (Stripe)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Assinaturas (
    Id              UUID PRIMARY KEY,
    UsuarioId       UUID NOT NULL REFERENCES Usuarios(Id) ON DELETE CASCADE,
    PlanoCodigo     TEXT NOT NULL,
    Status          TEXT NOT NULL DEFAULT 'ativo',
    StripeSubId     TEXT UNIQUE,
    StartedAt       TIMESTAMPTZ,
    EndsAt          TIMESTAMPTZ,
    CreatedAt       TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_assinaturas_usuario ON Assinaturas(UsuarioId);
CREATE INDEX IF NOT EXISTS idx_assinaturas_stripe ON Assinaturas(StripeSubId);

-- ---------------------------------------------------------------------
-- Sementes iniciais de planos (gratuito, estudante, instituicao)
-- ---------------------------------------------------------------------
INSERT INTO Planos (Id, Codigo, Nome, PrecoMensalBRL, LimiteCursosGratuitos, CreatedAt)
VALUES
    ('11111111-1111-1111-1111-111111111101', 'gratuito', 'Gratuito', 0.00, 1, now()),
    ('11111111-1111-1111-1111-111111111102', 'estudante', 'Estudante', 49.00, 10, now()),
    ('11111111-1111-1111-1111-111111111103', 'instituicao', 'Instituição', 299.00, 500, now())
ON CONFLICT (Codigo) DO NOTHING;

#!/usr/bin/env python3
"""Exercita todas as rotas da API do Nebula e reporta o resultado.

Uso:
    python scripts/smoke_api.py --base-url http://localhost:8080 --password "..."

O script cria dados com sufixo único, então pode rodar repetidamente contra o
mesmo banco. Falhas são listadas no final e o processo termina com código 1.
"""

from __future__ import annotations

import argparse
import json
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from dataclasses import dataclass, field
from typing import Any

TIMEOUT = 30.0


@dataclass
class Run:
    base_url: str
    password: str
    results: list[tuple[str, str, str]] = field(default_factory=list)
    failures: int = 0
    requests: int = 0

    def call(
        self,
        method: str,
        path: str,
        *,
        expected: int | tuple[int, ...] = 200,
        body: Any = None,
        token: str | None = None,
        headers: dict[str, str] | None = None,
    ) -> Any:
        url = self.base_url.rstrip("/") + path
        data = None
        request_headers = {"Accept": "application/json"}
        if body is not None:
            data = json.dumps(body).encode("utf-8")
            request_headers["Content-Type"] = "application/json"
        if token:
            request_headers["Authorization"] = f"Bearer {token}"
        if headers:
            request_headers.update(headers)

        request = urllib.request.Request(url, data=data, headers=request_headers, method=method)
        self.requests += 1
        try:
            with urllib.request.urlopen(request, timeout=TIMEOUT) as response:
                status = response.status
                raw = response.read()
                response_headers = dict(response.headers.items())
        except urllib.error.HTTPError as error:
            status = error.code
            raw = error.read()
            response_headers = dict(error.headers.items())
        except urllib.error.URLError as error:
            raise SystemExit(f"Falha de rede em {method} {path}: {error.reason}") from error

        expected_tuple = expected if isinstance(expected, tuple) else (expected,)
        payload: Any = None
        if raw:
            text = raw.decode("utf-8", errors="replace")
            content_type = response_headers.get("Content-Type", "")
            if "json" in content_type:
                try:
                    payload = json.loads(text)
                except json.JSONDecodeError:
                    payload = text
            else:
                payload = text

        if status not in expected_tuple:
            preview = json.dumps(payload, ensure_ascii=False)[:500] if payload is not None else "<vazio>"
            raise AssertionError(f"{method} {path}: esperado {expected_tuple}, recebido {status}: {preview}")

        return payload

    def step(self, name: str, function) -> Any:
        try:
            value = function()
            self.results.append((name, "PASS", ""))
            print(f"PASS  {name}")
            return value
        except Exception as error:  # noqa: BLE001 - relatório precisa seguir após uma falha
            self.failures += 1
            message = str(error)
            self.results.append((name, "FAIL", message))
            print(f"FAIL  {name}: {message}")
            return None

    def expect(self, condition: bool, message: str) -> None:
        if not condition:
            raise AssertionError(message)

    def summary(self) -> int:
        total = len(self.results)
        passed = total - self.failures
        print()
        print("=" * 72)
        print(f"Rotas exercitadas: {self.requests} requisições em {total} cenários")
        print(f"Resultado: {passed}/{total} cenários aprovados, {self.failures} falhas")
        if self.failures:
            print()
            print("Falhas:")
            for name, state, message in self.results:
                if state == "FAIL":
                    print(f"  - {name}: {message}")
        print("=" * 72)
        return 0 if self.failures == 0 else 1


def main() -> int:
    parser = argparse.ArgumentParser(description="Smoke test completo da API do Nebula.")
    parser.add_argument("--base-url", default="http://localhost:8080")
    parser.add_argument("--password", required=True, help="Senha das contas de demonstração.")
    parser.add_argument("--rate-limit", action="store_true", help="Valida o bloqueio 429 após 20 logins inválidos.")
    args = parser.parse_args()

    run = Run(args.base_url, args.password)

    suffix = uuid.uuid4().hex[:8]
    student_email = "aluno@nebula.dev"
    student2_email = "aluna@nebula.dev"
    professor_email = "professor@nebula.dev"
    coordinator_email = "coordenacao@nebula.dev"
    admin_email = "admin@nebula.dev"

    # ---------------------------------------------------------------- público
    def public_surface():
        root = run.call("GET", "/")
        run.expect(root.get("name") == "Nebula API", "nome da API inesperado")
        health = run.call("GET", "/health")
        run.expect(health.get("status") == "healthy", "health não está saudável")
        swagger = run.call("GET", "/swagger/v1/swagger.json")
        paths = swagger.get("paths", {})
        run.expect(len(paths) >= 25, f"Swagger com poucas rotas: {len(paths)}")
        return len(paths)

    paths = run.step("superfície pública (/, /health, Swagger)", public_surface)

    def security_headers():
        response = urllib.request.urlopen(f"{run.base_url.rstrip('/')}/health", timeout=TIMEOUT)
        headers = response.headers
        run.expect(headers.get("X-Content-Type-Options") == "nosniff", "nosniff ausente")
        run.expect(headers.get("X-Frame-Options") == "DENY", "X-Frame-Options ausente")
        run.expect(headers.get("Referrer-Policy") == "no-referrer", "Referrer-Policy ausente")
        if run.base_url.startswith("https://"):
            run.expect(headers.get("Strict-Transport-Security") is not None, "HSTS ausente em HTTPS")
        return True

    run.step("cabeçalhos de segurança e HSTS", security_headers)

    # ------------------------------------------------------------------ auth
    def unauthenticated():
        run.call("GET", "/api/dashboard", expected=401)
        run.call("GET", "/api/auth/me", expected=401)
        run.call("GET", "/api/dashboard", expected=401, token="token-invalido")
        run.call(
            "POST",
            "/api/auth/login",
            expected=401,
            body={"email": student_email, "password": "SenhaErrada@1"},
        )
        return True

    run.step("rotas protegidas rejeitam acesso anônimo e senha errada", unauthenticated)

    accounts: dict[str, dict] = {}

    def login_all():
        for key, email in [
            ("student", student_email),
            ("student2", student2_email),
            ("professor", professor_email),
            ("coordinator", coordinator_email),
            ("admin", admin_email),
        ]:
            auth = run.call("POST", "/api/auth/login", body={"email": email, "password": run.password})
            accounts[key] = auth
            me = run.call("GET", "/api/auth/me", token=auth["accessToken"])
            run.expect(me["email"] == email, f"/me divergente para {email}")
        return len(accounts)

    run.step("login e /me nos cinco papéis", login_all)

    def token_rotation():
        auth = accounts["student"]
        rotated = run.call("POST", "/api/auth/refresh", body={"refreshToken": auth["refreshToken"]})
        run.expect(rotated["refreshToken"] != auth["refreshToken"], "refresh token não rotacionou")
        run.call("POST", "/api/auth/refresh", expected=401, body={"refreshToken": auth["refreshToken"]})
        run.call("POST", "/api/auth/logout", expected=204, body={"refreshToken": rotated["refreshToken"]})
        run.call("POST", "/api/auth/refresh", expected=401, body={"refreshToken": rotated["refreshToken"]})
        accounts["student"]["accessToken"] = rotated["accessToken"]
        return True

    run.step("rotação de refresh token, replay e logout", token_rotation)

    created_account: dict[str, Any] = {}

    def registration_and_admin():
        email = f"smoke-{suffix}@nebula.dev"
        created = run.call(
            "POST",
            "/api/auth/register",
            body={"email": email, "name": f"Conta Smoke {suffix}", "password": "Smoke@Test#2026"},
        )
        created_account["id"] = created["id"]
        auth = run.call("POST", "/api/auth/login", body={"email": email, "password": "Smoke@Test#2026"})
        created_account["token"] = auth["accessToken"]

        run.call(
            "POST",
            "/api/auth/register",
            expected=409,
            body={"email": email, "name": "Duplicada", "password": "Smoke@Test#2026"},
        )
        run.call(
            "PATCH",
            f"/api/auth/accounts/{created['id']}/role",
            expected=403,
            token=accounts["student"]["accessToken"],
            body={"role": "Professor"},
        )
        changed = run.call(
            "PATCH",
            f"/api/auth/accounts/{created['id']}/role",
            token=accounts["admin"]["accessToken"],
            body={"role": "Professor"},
        )
        run.expect(changed["role"] == "Professor", "papel não foi alterado")

        run.call(
            "POST",
            f"/api/auth/accounts/{created['id']}/deactivate",
            expected=204,
            token=accounts["admin"]["accessToken"],
        )
        run.call("GET", "/api/auth/me", expected=401, token=created_account["token"])
        run.call(
            "POST",
            "/api/auth/login",
            expected=403,
            body={"email": email, "password": "Smoke@Test#2026"},
        )
        return True

    run.step("registro, papel administrativo, desativação imediata do token", registration_and_admin)

    # -------------------------------------------------------------- academic
    course: dict[str, Any] = {}
    enrollment: dict[str, Any] = {}

    def academic_flow():
        courses = run.call("GET", "/api/academic/courses", token=accounts["student"]["accessToken"])
        run.expect(len(courses) >= 3, "disciplinas de demonstração ausentes")

        run.call(
            "POST",
            "/api/academic/courses",
            expected=403,
            token=accounts["student"]["accessToken"],
            body={"code": f"X{suffix[:6].upper()}", "title": "Sem permissão", "credits": 2},
        )

        course.update(
            run.call(
                "POST",
                "/api/academic/courses",
                token=accounts["professor"]["accessToken"],
                body={"code": f"SMK{suffix[:6].upper()}", "title": f"Laboratório Smoke {suffix}", "credits": 4},
            )
        )
        run.expect(course["professorId"] == accounts["professor"]["account"]["id"], "docente não vinculado")

        enrollment.update(
            run.call(
                "POST",
                "/api/academic/enrollments",
                token=accounts["student"]["accessToken"],
                body={"courseId": course["id"]},
            )
        )
        run.call(
            "POST",
            "/api/academic/enrollments",
            expected=409,
            token=accounts["student"]["accessToken"],
            body={"courseId": course["id"]},
        )
        mine = run.call("GET", "/api/academic/enrollments/me", token=accounts["student"]["accessToken"])
        run.expect(any(item["id"] == enrollment["id"] for item in mine), "matrícula não listada")

        graded = run.call(
            "POST",
            f"/api/academic/enrollments/{enrollment['id']}/grade",
            token=accounts["professor"]["accessToken"],
            body={"grade": 9.7},
        )
        run.expect(graded["grade"] == 9.7, "nota não registrada")
        run.call(
            "POST",
            f"/api/academic/enrollments/{enrollment['id']}/grade",
            expected=403,
            token=accounts["student"]["accessToken"],
            body={"grade": 10},
        )
        completed = run.call(
            "POST",
            f"/api/academic/enrollments/{enrollment['id']}/complete",
            token=accounts["professor"]["accessToken"],
        )
        run.expect(completed["status"] == "Completed", "matrícula não concluída")
        summary = run.call("GET", "/api/academic/summary", token=accounts["student"]["accessToken"])
        run.expect(summary["completedEnrollments"] >= 2, "resumo acadêmico não atualizou")
        return True

    run.step("acadêmico: disciplina, matrícula, nota, conclusão e resumo", academic_flow)

    # ----------------------------------------------------------- marketplace
    listing: dict[str, Any] = {}

    def marketplace_flow():
        listing.update(
            run.call(
                "POST",
                "/api/marketplace/listings",
                token=accounts["student2"]["accessToken"],
                body={
                    "title": f"Notebook de estudos {suffix}",
                    "description": "Equipamento usado em bom estado, com carregador e capa protetora.",
                    "kind": "Sale",
                    "condition": "Good",
                    "price": 1250.50,
                    "category": "Informática",
                },
            )
        )
        updated = run.call(
            "PATCH",
            f"/api/marketplace/listings/{listing['id']}",
            token=accounts["student2"]["accessToken"],
            body={
                "title": f"Notebook de estudos {suffix} (revisado)",
                "description": "Equipamento usado em bom estado, com carregador, capa e garantia de 3 meses.",
                "condition": "LikeNew",
                "category": "Informática",
            },
        )
        run.expect(updated["condition"] == "LikeNew", "anúncio não atualizado")

        run.call(
            "PATCH",
            f"/api/marketplace/listings/{listing['id']}",
            expected=403,
            token=accounts["student"]["accessToken"],
            body={
                "title": "Edição indevida",
                "description": "Outro usuário não pode editar este anúncio.",
                "condition": "Good",
                "category": "Informática",
            },
        )

        search = run.call(
            "GET",
            f"/api/marketplace/listings?search={urllib.parse.quote(suffix)}&page=1&pageSize=10",
            token=accounts["student"]["accessToken"],
        )
        run.expect(search["total"] >= 1, "busca não encontrou o anúncio disponível")
        filtered = run.call(
            "GET",
            "/api/marketplace/listings?kind=Sale&category=Inform%C3%A1tica&pageSize=50",
            token=accounts["student"]["accessToken"],
        )
        run.expect(
            any(item["id"] == listing["id"] for item in filtered["items"]),
            "filtros de tipo e categoria não retornaram o anúncio",
        )

        reserved = run.call(
            "POST",
            f"/api/marketplace/listings/{listing['id']}/reserve",
            token=accounts["student"]["accessToken"],
        )
        run.expect(reserved["status"] == "Reserved", "anúncio não reservado")
        sold = run.call(
            "POST",
            f"/api/marketplace/listings/{listing['id']}/complete",
            token=accounts["student"]["accessToken"],
        )
        run.expect(sold["status"] == "Completed", "anúncio não concluído")

        second = run.call(
            "POST",
            "/api/marketplace/listings",
            token=accounts["student"]["accessToken"],
            body={
                "title": f"Doação de apostilas {suffix}",
                "description": "Apostilas de cálculo e álgebra para retirada no campus.",
                "kind": "Donation",
                "condition": "Fair",
                "price": None,
                "category": "Matemática",
            },
        )
        cancelled = run.call(
            "POST",
            f"/api/marketplace/listings/{second['id']}/cancel",
            token=accounts["student"]["accessToken"],
        )
        run.expect(cancelled["status"] == "Cancelled", "anúncio não cancelado")

        mine = run.call("GET", "/api/marketplace/listings/mine", token=accounts["student2"]["accessToken"])
        run.expect(any(item["id"] == listing["id"] for item in mine), "meus anúncios não listou")
        return True

    run.step("marketplace: criar, editar, reservar, concluir, cancelar e buscar", marketplace_flow)

    # ---------------------------------------------------------------- groups
    group: dict[str, Any] = {}

    def groups_flow():
        group.update(
            run.call(
                "POST",
                "/api/groups",
                token=accounts["student"]["accessToken"],
                body={
                    "name": f"Grupo Smoke {suffix}",
                    "subject": "Engenharia de Software",
                    "description": "Encontros para revisar arquitetura, testes e entrega contínua.",
                    "capacity": 6,
                    "mode": "Online",
                    "meetingAt": "2026-12-20T19:00:00Z",
                    "location": "Sala virtual",
                },
            )
        )
        joined = run.call(
            "POST",
            f"/api/groups/{group['id']}/join",
            token=accounts["student2"]["accessToken"],
        )
        run.expect(joined["memberCount"] == 2, "entrada no grupo não contabilizada")
        detail = run.call("GET", f"/api/groups/{group['id']}", token=accounts["student2"]["accessToken"])
        run.expect(detail["isMember"] is True, "participação não reconhecida")
        mine = run.call("GET", "/api/groups/mine", token=accounts["student2"]["accessToken"])
        run.expect(any(item["id"] == group["id"] for item in mine), "grupo não listado em /mine")
        left = run.call(
            "POST",
            f"/api/groups/{group['id']}/leave",
            token=accounts["student2"]["accessToken"],
        )
        run.expect(left["memberCount"] == 1, "saída do grupo não contabilizada")
        search = run.call(
            "GET",
            f"/api/groups?search={urllib.parse.quote(suffix)}",
            token=accounts["student"]["accessToken"],
        )
        run.expect(len(search) >= 1, "busca de grupos vazia")
        return True

    run.step("grupos: criar, entrar, detalhar, listar, sair e buscar", groups_flow)

    # ---------------------------------------------------------------- agenda
    def agenda_flow():
        task = run.call(
            "POST",
            "/api/agenda/tasks",
            token=accounts["student"]["accessToken"],
            body={
                "title": f"Revisar entrega {suffix}",
                "notes": "Conferir critérios de aceite antes do envio.",
                "priority": "High",
                "category": "Estudos",
                "dueAt": "2026-12-15T18:00:00Z",
            },
        )
        updated = run.call(
            "PUT",
            f"/api/agenda/tasks/{task['id']}",
            token=accounts["student"]["accessToken"],
            body={
                "title": f"Revisar entrega final {suffix}",
                "notes": "Conferir critérios de aceite e anexos.",
                "priority": "Critical",
                "category": "Estudos",
                "dueAt": "2026-12-16T18:00:00Z",
            },
        )
        run.expect(updated["priority"] == "Critical", "tarefa não atualizada")
        completed = run.call(
            "POST",
            f"/api/agenda/tasks/{task['id']}/complete",
            token=accounts["student"]["accessToken"],
        )
        run.expect(completed["isCompleted"] is True, "tarefa não concluída")
        reopened = run.call(
            "POST",
            f"/api/agenda/tasks/{task['id']}/reopen",
            token=accounts["student"]["accessToken"],
        )
        run.expect(reopened["isCompleted"] is False, "tarefa não reaberta")
        stats = run.call("GET", "/api/agenda/stats", token=accounts["student"]["accessToken"])
        run.expect(stats["total"] >= 1, "estatísticas vazias")
        listed = run.call(
            "GET",
            "/api/agenda/tasks?includeCompleted=true",
            token=accounts["student"]["accessToken"],
        )
        run.expect(any(item["id"] == task["id"] for item in listed), "tarefa não listada")
        run.call("DELETE", f"/api/agenda/tasks/{task['id']}", expected=204, token=accounts["student"]["accessToken"])
        return True

    run.step("agenda: criar, editar, concluir, reabrir, estatísticas e excluir", agenda_flow)

    # ------------------------------------------------------------ evaluation
    def evaluation_flow():
        proposal = run.call(
            "POST",
            "/api/evaluation/proposals",
            token=accounts["student"]["accessToken"],
            body={
                "title": f"Projeto Smoke {suffix}",
                "summary": "Proposta de pesquisa sobre observabilidade em sistemas acadêmicos, com métricas de adoção e qualidade.",
            },
        )
        submitted = run.call(
            "POST",
            f"/api/evaluation/proposals/{proposal['id']}/submit",
            token=accounts["student"]["accessToken"],
        )
        run.expect(submitted["status"] == "Submitted", "proposta não submetida")
        advised = run.call(
            "POST",
            f"/api/evaluation/proposals/{proposal['id']}/advisor",
            token=accounts["professor"]["accessToken"],
            body={"advisorId": accounts["professor"]["account"]["id"]},
        )
        run.expect(advised["advisorId"] == accounts["professor"]["account"]["id"], "orientador não vinculado")
        approved = run.call(
            "POST",
            f"/api/evaluation/proposals/{proposal['id']}/approve",
            token=accounts["professor"]["accessToken"],
        )
        run.expect(approved["status"] == "Approved", "proposta não aprovada")
        mine = run.call("GET", "/api/evaluation/proposals/mine", token=accounts["student"]["accessToken"])
        run.expect(any(item["id"] == proposal["id"] for item in mine), "proposta não listada")

        rejected_proposal = run.call(
            "POST",
            "/api/evaluation/proposals",
            token=accounts["student"]["accessToken"],
            body={
                "title": f"Projeto descartado {suffix}",
                "summary": "Proposta criada para validar a rejeição com parecer objetivo e rastreável na auditoria.",
            },
        )
        run.call(
            "POST",
            f"/api/evaluation/proposals/{rejected_proposal['id']}/submit",
            token=accounts["student"]["accessToken"],
        )
        refused = run.call(
            "POST",
            f"/api/evaluation/proposals/{rejected_proposal['id']}/reject",
            token=accounts["professor"]["accessToken"],
        )
        run.expect(refused["status"] == "Rejected", "proposta não rejeitada")

        report = run.call(
            "POST",
            "/api/evaluation/reports",
            token=accounts["student"]["accessToken"],
            body={
                "proposalId": proposal["id"],
                "title": f"Relatório Smoke {suffix}",
                "content": "Relatório com arquitetura, fontes de dados, modelo de risco, plano de validação e critérios de aceite definidos.",
            },
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/submit",
            token=accounts["student"]["accessToken"],
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/comments",
            token=accounts["student"]["accessToken"],
            body={"message": "Segue versão com o plano de validação revisado.", "isInternal": False},
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/comments",
            token=accounts["professor"]["accessToken"],
            body={"message": "Observação interna: conferir consistência das métricas.", "isInternal": True},
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/review/start",
            token=accounts["professor"]["accessToken"],
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/review/changes",
            token=accounts["professor"]["accessToken"],
            body={"comment": "Detalhe o plano de coleta e o tratamento de dados pessoais."},
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/submit",
            token=accounts["student"]["accessToken"],
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/review/start",
            token=accounts["professor"]["accessToken"],
        )
        final = run.call(
            "POST",
            f"/api/evaluation/reports/{report['id']}/review/approve",
            token=accounts["professor"]["accessToken"],
            body={"comment": "Plano de coleta e tratamento de dados aprovados."},
        )
        run.expect(final["status"] == "Approved", "relatório não aprovado")

        rejected = run.call(
            "POST",
            "/api/evaluation/reports",
            token=accounts["student"]["accessToken"],
            body={
                "proposalId": proposal["id"],
                "title": f"Relatório descartado {suffix}",
                "content": "Versão inicial criada apenas para validar o fluxo de rejeição com parecer objetivo e rastreável.",
            },
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{rejected['id']}/submit",
            token=accounts["student"]["accessToken"],
        )
        run.call(
            "POST",
            f"/api/evaluation/reports/{rejected['id']}/review/start",
            token=accounts["professor"]["accessToken"],
        )
        rejected_result = run.call(
            "POST",
            f"/api/evaluation/reports/{rejected['id']}/review/reject",
            token=accounts["professor"]["accessToken"],
            body={"comment": "Escopo insuficiente para a etapa atual."},
        )
        run.expect(rejected_result["status"] == "Rejected", "relatório não rejeitado")
        detail = run.call(
            "GET",
            f"/api/evaluation/reports/{report['id']}",
            token=accounts["student"]["accessToken"],
        )
        run.expect(detail["status"] == "Approved", "consulta do relatório divergente")
        my_reports = run.call(
            "GET",
            "/api/evaluation/reports/mine",
            token=accounts["student"]["accessToken"],
        )
        run.expect(any(item["id"] == report["id"] for item in my_reports), "relatório não listado em /mine")
        run.call(
            "GET",
            f"/api/evaluation/reports/{report['id']}",
            expected=401,
            token="token-invalido",
        )
        audit = run.call("GET", "/api/evaluation/audit", token=accounts["coordinator"]["accessToken"])
        run.expect(len(audit) >= 4, "auditoria sem registros")
        run.call(
            "GET",
            "/api/evaluation/audit",
            expected=403,
            token=accounts["student"]["accessToken"],
        )
        return True

    run.step("avaliação: proposta, orientador, relatório, ajustes, aprovação, rejeição e auditoria", evaluation_flow)

    # ------------------------------------------------------------- dashboard
    def dashboard_flow():
        for key in ["student", "student2", "professor", "coordinator", "admin"]:
            dashboard = run.call("GET", "/api/dashboard", token=accounts[key]["accessToken"])
            run.expect(dashboard["account"]["email"] == accounts[key]["account"]["email"], f"painel de {key} divergente")
        return True

    run.step("painel agregado para os cinco papéis", dashboard_flow)

    # ------------------------------------------------------------ rate limit
    if args.rate_limit:
        def rate_limit_flow():
            blocked = False
            for attempt in range(1, 31):
                payload = run.call(
                    "POST",
                    "/api/auth/login",
                    expected=(401, 429),
                    body={"email": student_email, "password": f"Errada@{attempt}"},
                )
                if isinstance(payload, dict) and payload.get("title") == "rate_limited":
                    blocked = True
                    break
            run.expect(blocked, "limite de tentativas não bloqueou")
            return True

        run.step("rate limit no login após tentativas inválidas", rate_limit_flow)

    print()
    print(f"Swagger documenta {paths} caminhos.")
    return run.summary()


if __name__ == "__main__":
    sys.exit(main())

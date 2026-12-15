# 07 — Migração Hostinger (Dez/2026)

> **Data:** 08/12/2026 · **Status:** ✅ Concluída (cocamar no ar)
> **Fonte de verdade:** comportamento validado em execução real (não specs).

---

## 1. Contexto da perda

- VPS antigas (`217.216.89.186` cocari, `13.140.35.214` cocamar) derrubadas pelo provedor
- **Volume do banco perdido** — sem dump/off-site (débito histórico: backup só local)
- Código íntegro: repo `txnenterprise/mcr` + working copies locais
- GitHub Actions/Secrets sobreviveram (independentes das VPS)

## 2. Decisões

| Decisão | Valor |
|---|---|
| Arquitetura | **1 VPS** Hostinger — cocamar = homolog/PRD único |
| Domínio ativo | `mcr.cocamar.txnenterprise.com.br` |
| `mcr-homologacao` | **Fora de escopo** (perfil `homolog` desativado no compose/workflow) |
| `mcr.cocari` | Fora de escopo — reativar job `deploy-cocari` só com VPS nova |
| Dados | **Base limpa** com migrations + seed (volume antigo irrecuperável) |
| Código | Sempre no repo genérico `mcr` → GitHub |
| Config por VPS | Pastas locais `VPS-*` (fora do git do código) até recriar camadas de deploy por VPS no Actions |

## 3. Playbook que funcionou (reutilizar)

1. **Acesso:** 1º login por senha (plink `-hostkey SHA256:...` pinado) → instalar `id_rsa.pub` → SSH por chave
2. **Secrets antes do push:** `VPS_*_HOST`, `VPS_*_SSH_KEY` (privada nova), `DB_PASSWORD`, `JWT_SECRET_*`, `DOMAIN_*`
3. **1º deploy manual** (`SKIP_MIGRATIONS=false`) → CI só depois (`SKIP_MIGRATIONS=true` no workflow)
4. **Imagem do GHCR** (`ghcr.io/txnenterprise/mcr/mcr-api:latest`) — sem build na VPS
5. **Seed ordem:** migrations auto → roles auto → `ScriptSeedDadosMinimos.sql` (obrigatório: `ParametrizacaoMultiCalculoParceiro`) → usuários/estruturas via SQL
6. **Backup:** cron `/opt/backup-mcr.sh` (03:15, retenção 30d) + cópia pontual em `.acessos/`
7. **Smoke:** `/health` 200, login API 200, cert Let's Encrypt emitido

## 4. Estado validado (08/12/2026)

- 4 containers up: `mcr-api`, `mcr-postgres`, `mcr-nginx`, `mcr-acme`
- 85 tabelas, 5 roles, SSL público OK
- Usuários de teste criados (credenciais em `.acessos/` ou handoff local — **não versionar**):
  - `adminmcr@cocamar.com.br` → Administrador
  - `corretor@` / `consultor@` / `assistente@` / `gestorcanal@` `cocamar.com.br`
- Massas: Corretora Cocamar · CANAL-A/B/C · PONTO ATEN.-A/B/C (Maringá/PR) · estrutura A→A
- Job `deploy-cocari` com `if: false` no workflow

## 5. Segurança (regras)

- **NUNCA** commitar: senhas, `.env`, chaves SSH, IPs+credenciais combinados
- Credenciais de VPS vivem só em `E:\repos\_TXN\MCR\.acessos\` (fora do repo `mcr`)
- `.gitignore` do `mcr` cobre `.env`, `data/`, `deploy/**/*.env`
- Secrets só em GitHub Actions Settings

## 6. Pendências

1. Commit/push do workflow (cocari desativado) + docs — **feito nesta sessão se autorizado**
2. Recreate de cadastros de negócio (safras, culturas, seguradoras, produtos, clientes)
3. Backup off-site (hoje: cron local + 1 dump em `.acessos/`)
4. VPS cocari (produção antiga) — fase futura
5. Google Maps `v=3.64` vencido (débito anterior)

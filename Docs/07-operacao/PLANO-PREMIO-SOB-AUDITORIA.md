# Plano de Ajustes — Prêmio sob Auditoria (Contrato Cocamar)

> **Refito em:** 28/12/2026 · **Status:** Onda 1 executada e validada em homologação (28/12/2026) — produção aguardando confirmação (§10); gate de decisões (§3) segue aberto para as Ondas 2–3
> **Base:** relatório "Prêmio sob Auditoria" (`Premio-sob-Auditoria-MCR.pdf`, 13 págs.) + handoff `RETOMADA-PREMIO-SOB-AUDITORIA.md`
> **Fonte de verdade:** comportamento/código validado em 28/12/2026 > relatório (21/12) > docs antigos
> **Substitui:** §8 (Etapas 0–4) e §13 (Próximos passos) do RETOMADA — o restante do RETOMADA (contrato, D1–D13, evidências) permanece válido.

---

## 1. Estado atual validado (28/12/2026)

| Área | Situação real |
|---|---|
| Infra | VPS Hostinger única (acesso em `.acessos/` — fora do repo); **prod + homolog** no mesmo IP, deploy manual via SSH, sem GitHub Actions, `SKIP_MIGRATIONS=true` |
| Containers | `mcr-api` + `mcr-api-homolog` (imagem `mcr-api:local-20261223e`), `mcr-postgres` + `mcr-postgres-homolog` (healthy), `mcr-nginx`, `mcr-acme`; `/health` prod = 200 |
| Banco homolog | Clone integral da prod (15/12) + usuários de teste próprios — **com dados reais** (risco R4 mantido) |
| Git ⚠️ | `origin/main` = `cd5b71c` (15/12). **Clone local** alinhado + só as alterações de 23/12 não commitadas (grid de usuários paginado + primeiro acesso/`MustChangePassword`, 11 arquivos + untracked). **Servidor:** HEAD `0dc2907` (**3 commits atrás**) com **75 arquivos modificados não commitados** + untracked (`ParametrizacaoController.cs`, `nginx/custom.conf`, `docker-compose.homolog.yml`, arquivo residual `NUL`). **Código deployado ≠ repositório** |
| Dados prod (23/12, fora do plano contratual) | 101 PAs no canal GRUPO+, 12 consultores criados e vinculados a todas as PAs (decisão do usuário), Plano Ilimitado na Corretora |
| Etapa 1 (snapshot) | **Não feita:** `PremioTotal` continua `string` (`PropostaStatusAceitaEntity.cs:10`, idêntico local/servidor, sem modificação pendente); aceite pode gravar vazio (`PropostasStatusService` — RETOMADA §12); dashboard soma o **calculado** (`DashboardService.cs:245,449,475,505,571`), não o valor do aceite |
| Inexistente no código | Relatório Gerencial, faturamento/"já faturado", bloqueio por inadimplência, export de saída |
| PgBouncer | Estudado, **não implantado** (decisão do usuário: aguardar estudo de viabilidade) |
| Decisões | **Sem evidência de retorno dos sócios/jurídico** até 28/12 — D1–D13 e S1–S7 seguem abertos |

## 2. O que muda em relação ao plano original (RETOMADA §8)

1. **Nova Fase 0 (pré-requisito): reconciliação Git servidor × repo.** Em 21/12 eram 68 arquivos; hoje são 75 e o servidor está 3 commits atrás da `origin/main`. Nenhuma feature contratual deve nascer sobre working tree não versionado (risco de perda/divergência — a perda do volume em dezembro já mostrou o custo).
2. **Homologação já existe** como clone integral com dados reais — a decisão S5/R4 não é "criar homolog", é **mascarar/anonimizar ou restringir** antes da assinatura.
3. **Esforço do núcleo revisado:** 13–20 → **14–22 dias úteis** (Fase 0 incluída), Etapas 1–2 = 9–14 d úteis dentro do prazo contratual de 60 dias.
4. Itens de 23/12 (grid de usuários, primeiro acesso) entraram em produção **antes** da Etapa 1 — reforça a Fase 0: primeiro versionar, depois evoluir.

## 3. Gate de decisões (antes de qualquer fase de desenvolvimento)

Etapa 0 original, **inalterada em conteúdo**, com prioridades: **D1, D2, D4, D5, D7, D9, D13** (altas — mexem no cálculo); D3 (data-base dos 60 dias e janela do 3.7); S1–S7, em especial **S4** (Etapas 1–2 embutidas no preço ou pacote fechado à parte — recomendação do relatório: à parte, cláusula 2.3) e **S5** (homolog com dados reais).

> Sem S4 fechado, as Fases 1–2 não devem começar: o preço fixo não paga o esforço (R3).

## 4. Fases do plano refeito

### Fase 0 — Reconciliação Git (1–2 dias) · pré-requisito de tudo

| # | Ação |
|---|---|
| 0.1 | Snapshot atual do servidor: `pg_dump` + tarball do working tree + patch completo (o patch de 15/12 está desatualizado) |
| 0.2 | Diff de 3 vias: working tree do servidor × `origin/main` (`cd5b71c`) — separar o que já está commitado, o que é novo e o que conflita (atenção: 75 arquivos, ~18,7k inserções/16,5k deleções — verificar churn de fim de linha/espaços antes de aceitar) |
| 0.3 | Commitar em branch (`feat/reconciliacao-pos-migracao`): primeiro as alterações de 23/12 já presentes no clone local, depois o restante do servidor, com revisão arquivo a arquivo; pares `.js`/`.min.js` sempre juntos |
| 0.4 | Higiene: remover arquivo residual `NUL`; decidir versão para `ParametrizacaoController.cs`, `nginx/custom.conf`, `docker-compose.homolog.yml` |
| 0.5 | **Critério de pronto:** clone limpo reproduz a imagem deployada (`local-20261223e` ou sucessora construída do repo); rollback = patch + dump da 0.1 |

### Fase 1 — Snapshot do aceite / base de cálculo (4–6 dias) · cat. A, D, E

| # | Ação |
|---|---|
| 1.1 | Modelagem: snapshot **decimal** imutável do prêmio no aceite (+ subvenções/LMI se D2 confirmar inclusão), campo de **origem** (digitado × calculado × backfill), precisão/moeda |
| 1.2 | Aceite exige prêmio válido (parser pt-BR; sem prêmio → recusar, com a regra de transição definida em D2/D5); imutabilidade no service (update de aceite ignorado/bloqueado) |
| 1.3 | Correção de prêmio errado com trilha: evento + justificativa obrigatória; **congela** após o faturamento do trimestre (D5) |
| 1.4 | Competência pela **data do aceite em America/Sao_Paulo** (hoje `DateTime.UtcNow` — RETOMADA §12; revalidar na implementação) |
| 1.5 | Backfill dos aceites existentes com origem marcada (D7); migration aditiva, janela controlada, dump prévio, validada **antes no clone de homologação** |
| 1.6 | Dashboard e totais passam a somar o **snapshot**, não o calculado; justificativa de alteração conforme D6 |

### Fase 2 — Relatório Gerencial + faturamento (5–8 dias) · cat. B, C

| # | Ação |
|---|---|
| 2.1 | **Extração 3.7 primeiro** (SQL/relatório provisório conferido pelo cliente) assim que assinar — não esperar a tela |
| 2.2 | Layout Anexo II validado (7.4: 10 dias úteis, silêncio aprova) — campos mínimos + totalizadores (trimestre, acumulado, franquia R$ 5 mi proporcional, excedente, 0,30%, já faturado, a faturar) |
| 2.3 | Tela permanente — fonte oficial (3.5) — com registro de "já faturado" por trimestre alimentado no sistema (D8) e export |
| 2.4 | Contestação em 5 dias úteis só contra o próprio relatório (3.6) — log de geração/alteração imutável |

### Fase 3 — Operação e compliance (4–6 dias + rotina) · cat. F–J, L

| # | Ação |
|---|---|
| 3.1 | SLA 98%: medição consultável (uptime/health), aviso de manutenção 48h, regra 90–98% conforme D10 |
| 3.2 | Controle de horas de suporte (16h/mês; triagem incidente × melhoria e treinamento conforme D12) |
| 3.3 | Bloqueio por inadimplência (14.1) — escopo conforme D11 |
| 3.4 | Export de saída (9.4: 30 dias) + expurgo (60 dias) **preservando logs por 5 anos** (6.7 × 9.4) |
| 3.5 | Runbook LGPD (incidente 48h) e **decisão homolog**: mascarar dados do clone ou restringir acesso — antes da assinatura (S5/R4) |
| 3.6 | Checklist de regressão pré-deploy (hoje inexistente formal) |
| 3.7 | PgBouncer modo `session` (estudo pronto, ~1 dia) — **somente se o estudo de viabilidade for aprovado** |

### Fase 4 — Conciliação com seguradoras (opcional, 6–10 dias) · cat. K

Importar relatórios das seguradoras + fila de divergências. **Não é obrigação contratual** (fonte oficial = Relatório Gerencial, 3.5). Só como proposta comercial à parte (2.3), se houver disputa ou decisão de prudência (S7).

## 5. Marcos contratuais que governam o cronograma

- **D0 = assinatura** (confirmar em D3) → relatório entregue em **≤ 60 dias** (6.6); layout validado em **10 dias úteis**, silêncio aprova (7.4); até lá vale a extração (3.7).
- Competência = mês/trimestre do **aceite**; eventos posteriores não reduzem a base (3.3) — é o que a Fase 1 precisa garantir tecnicamente.

## 6. Riscos atualizados

| # | Risco | Mitigação |
|---|---|---|
| R1 | Prazo de 60 dias (6.6) estourar por Etapa 0 arrastada | Gate §3 com prazo interno; extração 3.7 cedo (2.1) |
| R2 | Infra "sem limite de usuários" em VM única (gargalo: Postgres `max_connections=100` < 165) | PgBouncer na Fase 3 (3.7), sem upgrade de VM |
| R3 | Preço × esforço (fixo não paga 14–22 d) | S4: Fases 1–2 como pacote fechado à parte (2.3) |
| R4 | Homologação com **dados reais** clonados da prod (LGPD) | 3.5 antes da assinatura |
| R5 | Aceite incontestável (se D9 confirmar): erro de digitação vira cobrança | Trio crítico D2+D5+D9 no gate; Fase 1.2/1.3 |
| R6 | Prova em disputa | Snapshot + logs (Fase 1) é a defesa; prioridade absoluta |
| **R7 (novo)** | **Perda/divergência do working tree do servidor** (75 arquivos não commitados; código deployado ≠ repo) | **Fase 0 antes de qualquer feature** |
| R8 | Deploy manual sem pipeline de regressão, sobre base limpa recriada | 3.6 + validação prévia no clone de homologação (1.5) |

## 7. Validação por fase (sem sucesso sem evidência)

- **Fase 0:** `git status` limpo nos dois lados; build do repo ≡ comportamento da imagem em homologação; `/health` 200.
- **Fase 1:** aceite sem prêmio recusado; snapshot imutável a tentativa de alteração; backfill com contagem conferida contra dump prévio; testes no clone de homologação antes da prod.
- **Fase 2:** relatório confere centavo a centavo com a extração 3.7 do mesmo período; totalizadores do Anexo II.
- **Fase 3:** medição de SLA consultável; export gerado em teste; runbook exercitado ao menos em simulação de mesa.

## 8. Fora deste plano (não misturar escopo)

- `Docs/04-correcoes/PLANO-CORRECOES.md` (débitos técnicos: Data Protection Keys, view discovery, Google Maps `v=3.64` vencido, cotação multi-cálculo etc.) — backlog técnico separado; só entram aqui itens que bloqueiam as fases (ex.: não há testes automatizados → Fase 1 exige testes mínimos do service de aceite).
- Monitoramento da Lavoura Etapa 4 (NDVI/worker), decisão de PgBouncer (3.7 condicionada), recriação de cadastros de negócio da base limpa.

## 9. Próxima ação (ordem)

1. **Aprovar este plano** e autorizar a **Fase 0** (independe dos sócios — é proteção do que já está em produção).
2. Levar o gate §3 (D1–D13/S1–S7) aos sócios/jurídico com prazo — em especial S4 antes de assinar.
3. Assinar → dispara o relógio de 60 dias → extração 3.7 (2.1) + Fase 1 com janela de migration controlada.

---

*Apêndice de evidências (validadas em 28/12/2026): `PropostaStatusAceitaEntity.cs:10` (`PremioTotal string`, local = servidor, sem diff pendente) · `DashboardService.cs:245,449,475,505,571` (soma o calculado) · ausência de Relatório Gerencial/Faturamento no código · git: local `main=origin/main cd5b71c` + 23/12 não commitado; servidor `0dc2907` (behind 3) + 75 arquivos modificados. Demais evidências do relatório original: RETOMADA §12.*

---

## 10. Execução da Onda 1 (28/12/2026) — homologação validada

Branch `feat/premio-sob-auditoria-onda1` (a partir de `feat/reconciliacao-pos-migracao`), com workspace limpo em disco saudável; o clone antigo em `E:\Backup` tinha arquivos corrompidos e foi substituído.

- **Snapshot do aceite (cat. A):** `PremioTotalSnapshot`/`PremioSnapshotOrigem`/`SubFederalSnapshot`/`SubEstadualSnapshot` em `PropostaStatusAceitaEntity`; parser pt-BR (`Helpers/PremioTotalParser.cs`: `R$`, milhar `.`, decimal `,`); aceite sem prêmio válido (> 0) é recusado no service; imutabilidade entre re-aceites (valor divergente do já registrado é recusado); dashboard usa snapshot nos status derivados de aceite/apólice/endosso (Evolução Temporal e card global seguem calculados — métricas de pipeline).
- **Migration** `AddPremioSnapshotAceite` (aditiva) com backfill em SQL: `BACKFILL_DIGITADO` a partir do texto digitado, fallback `BACKFILL_CALCULADO` pela soma de `PropostasProdutos`. Em homologação: **6/6 aceites `BACKFILL_DIGITADO`**, valores conferidos 1:1 com os textos originais.
- **Mascaramento da homologação (cat. I):** executado com o script versionado `scripts/mascarar-homolog.sql` (guarda `current_database() = 'txn_mcr_homolog'`, dump prévio `txn_mcr_homolog_20261228_pre_onda1.dump`); usuários de teste `@mcr-homo`/`@homolog.local` preservados, demais anonimizados/bloqueados; clientes/beneficiários/segurados com dados sintéticos e imagens anuladas. Verificado: 0 usuários e 0 CPFs reais restantes.
- **Regressão (cat. L):** checklist em `REGRESSAO-PRE-DEPLOY.md`; dumps da Fase 0 em `.acessos/backups-fase0-20261228` com hashes conferidos.
- **Deploy homolog:** imagem `mcr-api:local-20261228a`, migration aplicada em janela com `SKIP_MIGRATIONS=false` apenas no homolog (restaurado `true`), `/health` 200. Testes funcionais via formulário real de status (admin de teste): prêmio vazio recusado ✅ · prêmio divergente recusado por imutabilidade ✅ · prêmio igual (`R$ 10.530,00`) aceito gravando snapshot 10530.00 ✅.
- **Produção (autorizada pelo usuário em 28/12/2026):** dump pré-deploy `txn_mcr_20261228_pre_onda1_prod.dump` (sha256 conferido, cópia em `.acessos/backups-fase0-20261228`); imagem `mcr-api:local-20261228a` em produção, migration aplicada e backfill **4/4 `BACKFILL_DIGITADO`** conferido 1:1 com os textos; `/health` 200 e login 200. Rollback: tag `local-20261223e` + dump pré-deploy. Merge da branch em `main` segue pendente de decisão humana.

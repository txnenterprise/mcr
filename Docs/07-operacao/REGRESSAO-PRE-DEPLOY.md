# Checklist de Regressão Pré-Deploy — MCR (VPS Hostinger)

> Uso obrigatório antes/depois de cada deploy manual via SSH (prod e homolog).
> Deploy atual: manual, sem GitHub Actions; imagem local construída na VPS a partir de `/opt/mcr-cocamar`.
> **Nunca** commitar `.env`, dumps ou segredos. **Nunca** rodar migration em produção sem dump prévio + janela.

## 1. Pré-deploy (local)

- [ ] Branch correta e limpa (`git status`); base = código que será deployado
- [ ] `dotnet build MCR.API/MCR.API.csproj -c Release` com **0 erros**
- [ ] Se mudou ViewComponent: copiar views de `Views/X/Components/*` para `Views/Shared/Components/*`
- [ ] Se mudou JS: deployar **`.js` e `.min.js`** (Production carrega o `.min.js`)
- [ ] Migrations novas revisadas (Up/Down, backfill idempotente quando aplicável)

## 2. Pré-deploy (servidor — snapshot)

- [ ] `pg_dump` do banco alvo em `/root/mcr-backups/` com sha256 registrado
- [ ] Tarball/patch do working tree atual (`/opt/mcr-cocamar`) preservado
- [ ] Confirmar containers/ambientes: prod × homolog (bancos `txn_mcr` × `txn_mcr_homolog`)

## 3. Deploy

- [ ] Sincronizar código **excluindo `.env` e `data/`** (segredos e chaves DataProtection não são sobrescritos)
- [ ] Build da imagem nova com tag única (`local-YYYYMMDDx`): `docker build -t mcr-api:<tag> ./MCR.API`
- [ ] Verificar DLL na imagem quando houver dúvida de build: `strings /app/MCR.API.dll | grep -c '<termo>'` em container efêmero
- [ ] Se houver migration: `SKIP_MIGRATIONS=false` **só na primeira subida do ambiente alvo** (no homolog compose, alternar a linha `SKIP_MIGRATIONS` e restaurar `true` em seguida); acompanhar o log até aplicar
- [ ] Recriar **somente** o container do ambiente alvo (`mcr-api` ou `mcr-api-homolog`) com a tag nova

## 4. Smoke pós-deploy (nos dois ambientes afetados)

- [ ] `GET /health` = 200 (domínio do ambiente)
- [ ] Login MVC `/Login` carrega; login API `POST /api/auth/login` = 200
- [ ] Usuário com `MustChangePassword` é redirecionado para `/PrimeiroAcesso` (MVC) / 403 na API
- [ ] Dashboard carrega (KPIs/status) e grid de Usuários pagina/busca
- [ ] Fluxo crítico do deploy exercitado (ex.: salvar status de proposta; aceite com prêmio válido grava snapshot, sem prêmio é recusado)
- [ ] Logs do container sem erros de startup/migration nos primeiros minutos

## 5. Rollback

- [ ] Voltar a tag anterior da imagem no `.env`/compose do ambiente e recriar o container
- [ ] Se a migration for incompatível: restaurar o dump pré-deploy (snapshot do passo 2) — por isso o dump é obrigatório
- [ ] Registrar no handoff: tag nova/anterior, dump usado (se houve), resultado do smoke

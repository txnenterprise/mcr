# Gate para Sócios — Prêmio sob Auditoria (Contrato COCAMAR)

> Pacote de decisões para retorno dos sócios/jurídico. Preparado em 28/12/2026.
> **Nenhuma mensagem foi enviada automaticamente** — revisar e enviar pelo canal oficial.
> Referências completas: relatório "Prêmio sob Auditoria" (categorias A–L, dúvidas D1–D13, riscos R1–R6, decisões S1–S7).

## 1. O que já foi decidido e executado (não depende mais do gate)

| Item | Decisão | Estado |
|---|---|---|
| D2 | Prêmio do aceite = **valor digitado** (snapshot decimal), subsídio conforme digitado | ✅ Em produção (Onda 1) |
| D1 | Retirada do aceite **não sai da base** (congela no aceite) | ✅ Assumido internamente |
| D5 | Correção de prêmio errado **com trilha** (evento + justificativa), **congela após faturar o trimestre** | ✅ Assumido + implementado na Onda 2 |
| D9 | Contestação só do próprio relatório; valor do aceite é a fonte | ✅ Assumido internamente |
| D13 | Endosso posterior **não altera a base** | ✅ Assumido internamente |
| Execução | Fase 0 (Git), Onda 1 (snapshot) e Onda 2 (Relatório Gerencial + faturamento) | ✅ Em produção (28/12/2026) |

## 2. O que falta decidir (perguntas aos sócios)

| # | Pergunta | Recomendação | Prioridade |
|---|---|---|---|
| D3 | Data-base do prazo de 60 dias: assinatura? E a extração 3.7 vale até a entrega ou até a validação do layout? | Assinatura; 3.7 até a validação | Prazo |
| D4 | O Anexo II deve inserir o fluxo de status que cita ("Proposta aceita → Devolutiva da Seguradora") antes de assinar? | Sim | Alta |
| D6 | Justificativa obrigatória em toda alteração ou só onde o fluxo exige? | Opcional no comum; obrigatória em retirada/cancelamento/correção | Média |
| D7 | Aceites pré-assinatura entram na base? | Sim, ano-calendário em curso (backfill já preservado) | Alta |
| D8 | "Já faturado" por trimestre é alimentado no sistema (aba de faturamento)? | Sim — já implementado na Onda 2 | Média |
| D10 | A medição de 98% (3.2) é a nossa? E a faixa 90–98%? | Nossa medição consultável; 90–98% como está no contrato | Média |
| D11 | Suspensão por inadimplência (14.1): todos os usuários ou só novos acessos? | Todos | Média |
| D12 | Triagem incidente × melhoria (2.3) e treinamento (6h) contam nas 16h/mês? | TXN classifica; treinamento não conta | Média |
| S1 | Aprovar as recomendações D1–D13 como posição negociadora? | Sim | — |
| S4 | Etapas 1–2 embutidas no preço ou pacote fechado à parte (2.3)? | Pacote à parte | Alta |
| S5 | Homologação com dados reais antes da assinatura? | **Resolvido**: homolog já mascarada (28/12/2026) | Encerrado |
| S6 | PgBouncer na Etapa 3 (165 usuários simultâneos)? | Sim, ~1 dia, sem trocar a VM | Média |
| S7 | Conciliação com seguradoras (Etapa 4) só em disputa/prudência? | Só sob demanda comercial | Baixa |

## 3. Riscos que o gate precisa endereçar

- **R1 Prazo:** 60 dias da assinatura (6.6) para entregar o relatório; layout validado em 10 dias úteis (7.4), silêncio aprova. A extração 3.7 já está pronta para conferir com o cliente.
- **R5 Aceite incontestável (D9):** erro de digitação vira cobrança — mitigado pelo snapshot com trilha de correção (D5) **antes** do faturamento do trimestre.
- **R3 Preço × esforço:** Onda 1 + Onda 2 somam ~14–22 dias úteis; sem S4 fechado, o esforço fica descoberto pelo fixo.

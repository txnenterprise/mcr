WITH params AS (
    SELECT CAST(2026 AS integer) AS ano, CAST(4 AS integer) AS trimestre, CAST(0 AS numeric) AS ja_faturado_anterior
),
periodo AS (
    SELECT make_date(ano, 1, 1) AS ano_ini,
           (make_date(ano, 1, 1) + ((trimestre * 3) || ' months')::interval)::date AS trim_fim_exclusivo,
           (make_date(ano, 1, 1) + (((trimestre - 1) * 3) || ' months')::interval)::date AS trim_ini,
           trimestre
    FROM params
),
calc AS (
    SELECT "PropostaId", SUM("PremioTotal") AS total_calc
    FROM "PropostasProdutos"
    GROUP BY "PropostaId"
),
aceites AS (
    SELECT ps."PropostaId",
           ps."UsuarioId",
           ps."NumeroProposta",
           (ps."DataStatus" AT TIME ZONE 'UTC' AT TIME ZONE 'America/Sao_Paulo') AS data_aceite_local,
           COALESCE(ps."PremioTotalSnapshot", c.total_calc) AS premio_base,
           COALESCE(ps."PremioSnapshotOrigem", CASE WHEN c.total_calc IS NOT NULL THEN 'CALCULO_SEM_SNAPSHOT' ELSE 'SEM_VALOR' END) AS origem_base,
           ps."PremioTotalSnapshot",
           ps."SubFederalSnapshot",
           ps."SubEstadualSnapshot"
    FROM "PropostasStatus" ps
    LEFT JOIN calc c ON c."PropostaId" = ps."PropostaId"
    WHERE ps."Discriminator" = 'PropostaStatusAceitaEntity'
),
aceite_unico AS (
    SELECT DISTINCT ON ("PropostaId") *
    FROM aceites
    ORDER BY "PropostaId", data_aceite_local
)
SELECT a."PropostaId" AS proposta_id,
       coalesce(nullif(a."NumeroProposta", ''), a."PropostaId"::text) AS numero_proposta,
       pa."NomeFantasia" AS ponto_atendimento,
       u."Name" AS usuario_aceite,
       seg."NomeFantasia" AS seguradora,
       cu."Nome" AS cultura,
       (sa."Descricao" || ' ' || sa."AnoReferencia") AS safra,
       a.premio_base AS premio_total_aceite,
       a.origem_base,
       a."PremioTotalSnapshot" AS premio_snapshot,
       a."SubFederalSnapshot" AS sub_federal_snapshot,
       a."SubEstadualSnapshot" AS sub_estadual_snapshot,
       p."DataCotacao" AS data_cotacao,
       p."Status" AS status_atual,
       a.data_aceite_local AS data_aceite
FROM aceite_unico a
JOIN "Propostas" p ON p."Id" = a."PropostaId"
LEFT JOIN "PontosAtendimento" pa ON pa."Id" = p."PontoAtendimentoId"
LEFT JOIN "AspNetUsers" u ON u."Id" = a."UsuarioId"
LEFT JOIN "Culturas" cu ON cu."Id" = p."CulturaId"
LEFT JOIN "Safras" sa ON sa."Id" = p."SafraId"
LEFT JOIN LATERAL (
    SELECT s2."NomeFantasia"
    FROM "PropostasProdutos" pp
    JOIN "Seguradoras" s2 ON s2."Id" = pp."SeguradoraId"
    WHERE pp."PropostaId" = p."Id"
    ORDER BY pp."Opcao"
    LIMIT 1
) seg ON true
CROSS JOIN periodo per
WHERE a.data_aceite_local >= per.trim_ini
  AND a.data_aceite_local < per.trim_fim_exclusivo
ORDER BY a.data_aceite_local;

WITH params AS (
    SELECT CAST(2026 AS integer) AS ano, CAST(4 AS integer) AS trimestre, CAST(0 AS numeric) AS ja_faturado_anterior
),
periodo AS (
    SELECT make_date(ano, 1, 1) AS ano_ini,
           (make_date(ano, 1, 1) + ((trimestre * 3) || ' months')::interval)::date AS trim_fim_exclusivo,
           (make_date(ano, 1, 1) + (((trimestre - 1) * 3) || ' months')::interval)::date AS trim_ini,
           trimestre
    FROM params
),
calc AS (
    SELECT "PropostaId", SUM("PremioTotal") AS total_calc
    FROM "PropostasProdutos"
    GROUP BY "PropostaId"
),
aceites AS (
    SELECT ps."PropostaId",
           (ps."DataStatus" AT TIME ZONE 'UTC' AT TIME ZONE 'America/Sao_Paulo') AS data_aceite_local,
           COALESCE(ps."PremioTotalSnapshot", c.total_calc) AS premio_base
    FROM "PropostasStatus" ps
    LEFT JOIN calc c ON c."PropostaId" = ps."PropostaId"
    WHERE ps."Discriminator" = 'PropostaStatusAceitaEntity'
),
aceite_unico AS (
    SELECT DISTINCT ON ("PropostaId") *
    FROM aceites
    ORDER BY "PropostaId", data_aceite_local
),
base AS (
    SELECT a.premio_base
    FROM aceite_unico a, periodo per
    WHERE a.data_aceite_local >= per.ano_ini
      AND a.data_aceite_local < per.trim_fim_exclusivo
),
trimestre AS (
    SELECT a.premio_base
    FROM aceite_unico a, periodo per
    WHERE a.data_aceite_local >= per.trim_ini
      AND a.data_aceite_local < per.trim_fim_exclusivo
),
totais AS (
    SELECT (SELECT count(*) FROM trimestre) AS qtd_aceites_trimestre,
           (SELECT count(*) FROM trimestre WHERE premio_base IS NULL) AS qtd_sem_valor,
           (SELECT COALESCE(sum(premio_base), 0) FROM trimestre) AS base_trimestre,
           (SELECT COALESCE(sum(premio_base), 0) FROM base) AS base_acumulada_ano,
           (SELECT (trimestre * 3 / 12.0) * 5000000 FROM periodo) AS franquia_proporcional,
           (SELECT ja_faturado_anterior FROM params) AS ja_faturado_anterior
)
SELECT qtd_aceites_trimestre,
       qtd_sem_valor,
       base_trimestre,
       base_acumulada_ano,
       franquia_proporcional,
       greatest(base_acumulada_ano - franquia_proporcional, 0) AS excedente_acumulado,
       greatest(base_acumulada_ano - franquia_proporcional, 0) * 0.003 AS remuneracao_acumulada_devida,
       ja_faturado_anterior,
       greatest(base_acumulada_ano - franquia_proporcional, 0) * 0.003 - ja_faturado_anterior AS remuneracao_trimestre
FROM totais;

DO $$
BEGIN
    IF current_database() <> 'txn_mcr_homolog' THEN
        RAISE EXCEPTION 'ABORTADO: banco % nao e txn_mcr_homolog', current_database();
    END IF;
END $$;

BEGIN;

UPDATE "AspNetUsers" u
SET "Name" = 'Usuario Homologacao',
    "Document" = '00000000000',
    "UserName" = 'anon.' || left(md5(u."Id"::text), 12) || '@homolog.local',
    "NormalizedUserName" = upper('anon.' || left(md5(u."Id"::text), 12) || '@homolog.local'),
    "Email" = 'anon.' || left(md5(u."Id"::text), 12) || '@homolog.local',
    "NormalizedEmail" = upper('anon.' || left(md5(u."Id"::text), 12) || '@homolog.local'),
    "PasswordHash" = 'HOMOLOGACAO_ANONIMIZADO',
    "SecurityStamp" = gen_random_uuid()::text,
    "PhoneNumber" = NULL,
    "MustChangePassword" = true,
    "LockoutEnabled" = true,
    "LockoutEnd" = now() + interval '100 years'
WHERE NOT (
    coalesce(u."Email", '') ILIKE '%@mcr-homo.com.br'
    OR coalesce(u."Email", '') ILIKE '%@homolog.local'
    OR coalesce(u."Email", '') ILIKE '%@teste.com.br'
);

WITH s AS (
    SELECT "Id", row_number() OVER (ORDER BY "Id") AS seq FROM "Clientes"
)
UPDATE "Clientes" c
SET "Nome" = 'Cliente Homologacao ' || s.seq::text,
    "CPF" = lpad(s.seq::text, 11, '0'),
    "ImagemCPF" = NULL,
    "RG" = lpad(s.seq::text, 9, '0'),
    "ImagemRG" = NULL,
    "DataNascimento" = '1900-01-01',
    "DataExpedicaoRG" = '1900-01-01',
    "OrgaoExpeditorRG" = 'HOMOLOGACAO',
    "EstadoCivil" = 'HOMOLOGACAO',
    "Sexo" = 'HOMOLOGACAO',
    "Telefone" = '(00) 00000-0000',
    "Celular" = '(00) 00000-0000',
    "Email" = 'anon' || s.seq::text || '@homolog.local',
    "Profissao" = 'HOMOLOGACAO',
    "FaixaRenda" = NULL,
    "Banco" = 'HOMOLOGACAO',
    "Agencia" = 'HOMOLOGACAO',
    "Conta" = 'HOMOLOGACAO',
    "ChavePIX" = 'HOMOLOGACAO',
    "Endereco" = 'HOMOLOGACAO',
    "Bairro" = 'HOMOLOGACAO',
    "Numero" = 'S/N',
    "Complemento" = NULL,
    "Cidade" = 'HOMOLOGACAO',
    "Estado" = 'XX',
    "CEP" = '00000-000'
FROM s WHERE c."Id" = s."Id";

WITH s AS (
    SELECT "Id", row_number() OVER (ORDER BY "Id") AS seq FROM "Beneficiarios"
)
UPDATE "Beneficiarios" b
SET "Nome" = 'Beneficiario Homologacao ' || s.seq::text,
    "CNPJ" = lpad(s.seq::text, 14, '0'),
    "ImagemCNPJ" = NULL,
    "Banco" = 'HOMOLOGACAO',
    "Agencia" = 'HOMOLOGACAO',
    "Conta" = 'HOMOLOGACAO',
    "ChavePIX" = 'HOMOLOGACAO'
FROM s WHERE b."Id" = s."Id";

WITH s AS (
    SELECT "Id", row_number() OVER (ORDER BY "Id") AS seq FROM "PropostasBeneficiarios"
)
UPDATE "PropostasBeneficiarios" pb
SET "Nome" = 'Beneficiario Homologacao ' || s.seq::text,
    "Documento" = lpad(s.seq::text, 14, '0'),
    "ImagemDocumento" = NULL,
    "Banco" = 'HOMOLOGACAO',
    "Agencia" = 'HOMOLOGACAO',
    "Conta" = 'HOMOLOGACAO',
    "ChavePIX" = 'HOMOLOGACAO'
FROM s WHERE pb."Id" = s."Id";

WITH s AS (
    SELECT "Id", row_number() OVER (ORDER BY "Id") AS seq FROM "PropostasSegurados"
)
UPDATE "PropostasSegurados" ps
SET "Nome" = 'Segurado Homologacao ' || s.seq::text,
    "CPF" = lpad(s.seq::text, 11, '0'),
    "Telefone" = NULL,
    "Email" = 'anon' || s.seq::text || '@homolog.local',
    "RelacaoParental" = 'HOMOLOGACAO'
FROM s WHERE ps."Id" = s."Id";

WITH s AS (
    SELECT "Id", row_number() OVER (ORDER BY "Id") AS seq FROM "CotacaoInformacaoBeneficiarios"
)
UPDATE "CotacaoInformacaoBeneficiarios" cb
SET "NomeBeneficiario" = 'Beneficiario Homologacao ' || s.seq::text,
    "CPFCNPJBeneficiario" = lpad(s.seq::text, 14, '0'),
    "BancoBeneficiario" = 'HOMOLOGACAO',
    "AgenciaBeneficiario" = 'HOMOLOGACAO',
    "ContaBeneficiario" = 'HOMOLOGACAO',
    "DigitoContaBeneficiario" = NULL
FROM s WHERE cb."Id" = s."Id";

WITH s AS (
    SELECT "Id", row_number() OVER (ORDER BY "Id") AS seq FROM "CotacaoInformacaoSegurados"
)
UPDATE "CotacaoInformacaoSegurados" cs
SET "Nome" = 'Segurado Homologacao ' || s.seq::text,
    "CPFCNPJ" = lpad(s.seq::text, 14, '0'),
    "CEP" = '00000-000',
    "Endereco" = 'HOMOLOGACAO',
    "Bairro" = 'HOMOLOGACAO',
    "Numero" = 'S/N',
    "Estado" = 'XX',
    "Cidade" = 'HOMOLOGACAO'
FROM s WHERE cs."Id" = s."Id";

UPDATE "PropostasStatus"
SET "NomeRespVistoria" = 'HOMOLOGACAO',
    "CPFRespVistoria" = '00000000000',
    "Telefone" = '(00) 00000-0000'
WHERE "Discriminator" LIKE 'PropostaStatusSinistro%';

COMMIT;

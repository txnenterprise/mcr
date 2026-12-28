using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MCR.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPremioSnapshotAceite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PremioSnapshotOrigem",
                table: "PropostasStatus",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PremioTotalSnapshot",
                table: "PropostasStatus",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SubEstadualSnapshot",
                table: "PropostasStatus",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SubFederalSnapshot",
                table: "PropostasStatus",
                type: "numeric",
                nullable: true);

            migrationBuilder.Sql("""
                WITH base AS (
                    SELECT "Id",
                        CASE
                            WHEN norm ~ '^-?[0-9]{1,3}(\.[0-9]{3})+(,[0-9]+)?$' THEN CAST(replace(replace(norm, '.', ''), ',', '.') AS numeric)
                            WHEN norm ~ '^-?[0-9]+,[0-9]+$' THEN CAST(replace(norm, ',', '.') AS numeric)
                            WHEN norm ~ '^-?[0-9]+\.[0-9]+$' THEN CAST(norm AS numeric)
                            WHEN norm ~ '^-?[0-9]+$' THEN CAST(norm AS numeric)
                        END AS valor
                    FROM (
                        SELECT "Id", replace(replace(btrim("PropostaStatusAceitaEntity_SubFederal"), 'R$', ''), ' ', '') AS norm
                        FROM "PropostasStatus" WHERE "Discriminator" = 'PropostaStatusAceitaEntity'
                    ) s
                )
                UPDATE "PropostasStatus" ps SET "SubFederalSnapshot" = base.valor
                FROM base WHERE ps."Id" = base."Id" AND base.valor IS NOT NULL;
                """);

            migrationBuilder.Sql("""
                WITH base AS (
                    SELECT "Id",
                        CASE
                            WHEN norm ~ '^-?[0-9]{1,3}(\.[0-9]{3})+(,[0-9]+)?$' THEN CAST(replace(replace(norm, '.', ''), ',', '.') AS numeric)
                            WHEN norm ~ '^-?[0-9]+,[0-9]+$' THEN CAST(replace(norm, ',', '.') AS numeric)
                            WHEN norm ~ '^-?[0-9]+\.[0-9]+$' THEN CAST(norm AS numeric)
                            WHEN norm ~ '^-?[0-9]+$' THEN CAST(norm AS numeric)
                        END AS valor
                    FROM (
                        SELECT "Id", replace(replace(btrim("PropostaStatusAceitaEntity_SubEstadual"), 'R$', ''), ' ', '') AS norm
                        FROM "PropostasStatus" WHERE "Discriminator" = 'PropostaStatusAceitaEntity'
                    ) s
                )
                UPDATE "PropostasStatus" ps SET "SubEstadualSnapshot" = base.valor
                FROM base WHERE ps."Id" = base."Id" AND base.valor IS NOT NULL;
                """);

            migrationBuilder.Sql("""
                WITH base AS (
                    SELECT "Id",
                        CASE
                            WHEN norm ~ '^-?[0-9]{1,3}(\.[0-9]{3})+(,[0-9]+)?$' THEN CAST(replace(replace(norm, '.', ''), ',', '.') AS numeric)
                            WHEN norm ~ '^-?[0-9]+,[0-9]+$' THEN CAST(replace(norm, ',', '.') AS numeric)
                            WHEN norm ~ '^-?[0-9]+\.[0-9]+$' THEN CAST(norm AS numeric)
                            WHEN norm ~ '^-?[0-9]+$' THEN CAST(norm AS numeric)
                        END AS valor
                    FROM (
                        SELECT "Id", replace(replace(btrim("PropostaStatusAceitaEntity_PremioTotal"), 'R$', ''), ' ', '') AS norm
                        FROM "PropostasStatus" WHERE "Discriminator" = 'PropostaStatusAceitaEntity'
                    ) s
                )
                UPDATE "PropostasStatus" ps
                SET "PremioTotalSnapshot" = base.valor, "PremioSnapshotOrigem" = 'BACKFILL_DIGITADO'
                FROM base WHERE ps."Id" = base."Id" AND base.valor IS NOT NULL AND ps."PremioTotalSnapshot" IS NULL;
                """);

            migrationBuilder.Sql("""
                WITH soma AS (
                    SELECT "PropostaId", SUM("PremioTotal") AS total, SUM("SubvencaoFederal") AS subfed, SUM("SubvencaoEstadual") AS subest
                    FROM "PropostasProdutos" GROUP BY "PropostaId"
                )
                UPDATE "PropostasStatus" ps
                SET "PremioTotalSnapshot" = soma.total,
                    "PremioSnapshotOrigem" = 'BACKFILL_CALCULADO',
                    "SubFederalSnapshot" = COALESCE(ps."SubFederalSnapshot", soma.subfed),
                    "SubEstadualSnapshot" = COALESCE(ps."SubEstadualSnapshot", soma.subest)
                FROM soma
                WHERE ps."Discriminator" = 'PropostaStatusAceitaEntity'
                  AND ps."PremioTotalSnapshot" IS NULL
                  AND ps."PropostaId" = soma."PropostaId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PremioSnapshotOrigem",
                table: "PropostasStatus");

            migrationBuilder.DropColumn(
                name: "PremioTotalSnapshot",
                table: "PropostasStatus");

            migrationBuilder.DropColumn(
                name: "SubEstadualSnapshot",
                table: "PropostasStatus");

            migrationBuilder.DropColumn(
                name: "SubFederalSnapshot",
                table: "PropostasStatus");
        }
    }
}

using Microsoft.EntityFrameworkCore;
using MCR.API.Entities;
using MCR.API.Repository;
using MCR.API.Services.Interfaces;

namespace MCR.API.Services.Implementations
{
    public class CulturaService : ICulturaService
    {
        private readonly DbContextMCR _context;

        public CulturaService(DbContextMCR context)
        {
            _context = context;
        }

        public async Task<CulturaEntity> ObterPorIdAsync(Guid id)
        {
            var entity = await _context.Culturas
                .FirstOrDefaultAsync(c => c.Id == id && !c.Excluido);

            if (entity == null)
            {
                return new CulturaEntity
                {
                    Sucesso = false,
                    Mensagem = "Cadastro não encontrado ou excluído."
                };
            }

            entity.Sucesso = true;
            return entity;
        }

        public async Task<IEnumerable<CulturaEntity>> ObterTodosPaginadoAsync(string cultura = null, string grupoMaturacao = null, string variedade = null, bool? ativo = null, int page = 1, int pageSize = 20)
        {
            var query = _context.Culturas
                .Where(c => !c.Excluido)
                .AsQueryable();

            if (!string.IsNullOrEmpty(cultura))
                query = query.Where(c => c.Nome.Contains(cultura));

            if (ativo.HasValue)
                query = query.Where(c => c.Ativo == ativo.Value);

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var results = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            foreach (var entity in results)
            {
                entity.TotalItems = totalItems;
                entity.TotalPages = totalPages;
                entity.Sucesso = true;
                entity.Mensagem = "Dados carregados com sucesso!";
            }

            return results;
        }

        public async Task<CulturaEntity> CadastrarAsync(CulturaEntity entity)
        {
            entity.Ativo = true;
            entity.Excluido = false;

            _context.Culturas.Add(entity);
            var retorno = await _context.SaveChangesAsync();
            entity.Sucesso = retorno > 0;
            entity.Mensagem = retorno > 0
                ? "Cadastrado com sucesso."
                : "Não foi possível cadastrar. Feche a tela e tente novamente.";

            return entity;
        }

        public async Task<CulturaEntity> AtualizarAsync(CulturaEntity entity)
        {
            _context.Culturas.Update(entity);
            var retorno = await _context.SaveChangesAsync();
            entity.Sucesso = retorno > 0;
            entity.Mensagem = retorno > 0
                ? "Atualizado com sucesso."
                : "Não foi possível atualizar. Feche a tela e tente novamente.";

            return entity;
        }

        // ===== Grupos de Maturação =====

        public async Task<List<CulturaMaturacaoEntity>> ObterGruposPorCulturaAsync(Guid culturaId)
        {
            return await _context.CulturaMaturacao
                .Include(g => g.Variedades)
                .Where(g => g.CulturaId == culturaId && !g.Excluido)
                .OrderBy(g => g.GrupoMaturacao)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<CulturaMaturacaoEntity> SalvarGrupoAsync(Guid culturaId, Guid? id, string nome)
        {
            nome = (nome ?? "").Trim();
            if (culturaId == Guid.Empty || string.IsNullOrWhiteSpace(nome))
                return new CulturaMaturacaoEntity { Ativo = false, Excluido = false };

            CulturaMaturacaoEntity entity;
            if (id.HasValue && id.Value != Guid.Empty)
            {
                entity = await _context.CulturaMaturacao.FindAsync(id.Value);
                if (entity == null || entity.Excluido)
                    return new CulturaMaturacaoEntity { Ativo = false, Excluido = false };
                entity.GrupoMaturacao = nome;
                _context.CulturaMaturacao.Update(entity);
            }
            else
            {
                var duplicado = await _context.CulturaMaturacao
                    .AnyAsync(g => g.CulturaId == culturaId && !g.Excluido && g.GrupoMaturacao == nome);
                if (duplicado)
                    return new CulturaMaturacaoEntity { Ativo = false, Excluido = false };

                entity = new CulturaMaturacaoEntity
                {
                    Id = Guid.NewGuid(),
                    CulturaId = culturaId,
                    GrupoMaturacao = nome,
                    Ativo = true,
                    Excluido = false
                };
                _context.CulturaMaturacao.Add(entity);
            }

            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> ExcluirGrupoAsync(Guid id)
        {
            var grupo = await _context.CulturaMaturacao.FindAsync(id);
            if (grupo == null || grupo.Excluido) return false;

            grupo.Excluido = true;
            grupo.Ativo = false;

            var variedades = await _context.CulturaMaturacaoVariedades
                .Where(v => v.CulturaMaturacaoId == id && !v.Excluido)
                .ToListAsync();
            foreach (var v in variedades)
            {
                v.Excluido = true;
                v.Ativo = false;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        // ===== Variedades =====

        public async Task<CulturaMaturacaoVariedadeEntity> SalvarVariedadeAsync(Guid grupoId, Guid? id, string nome)
        {
            nome = (nome ?? "").Trim();
            if (grupoId == Guid.Empty || string.IsNullOrWhiteSpace(nome))
                return new CulturaMaturacaoVariedadeEntity { Ativo = false, Excluido = false };

            CulturaMaturacaoVariedadeEntity entity;
            if (id.HasValue && id.Value != Guid.Empty)
            {
                entity = await _context.CulturaMaturacaoVariedades.FindAsync(id.Value);
                if (entity == null || entity.Excluido)
                    return new CulturaMaturacaoVariedadeEntity { Ativo = false, Excluido = false };
                entity.Nome = nome;
                _context.CulturaMaturacaoVariedades.Update(entity);
            }
            else
            {
                var duplicado = await _context.CulturaMaturacaoVariedades
                    .AnyAsync(v => v.CulturaMaturacaoId == grupoId && !v.Excluido && v.Nome == nome);
                if (duplicado)
                    return new CulturaMaturacaoVariedadeEntity { Ativo = false, Excluido = false };

                entity = new CulturaMaturacaoVariedadeEntity
                {
                    Id = Guid.NewGuid(),
                    CulturaMaturacaoId = grupoId,
                    Nome = nome,
                    Ativo = true,
                    Excluido = false
                };
                _context.CulturaMaturacaoVariedades.Add(entity);
            }

            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> ExcluirVariedadeAsync(Guid id)
        {
            var variedade = await _context.CulturaMaturacaoVariedades.FindAsync(id);
            if (variedade == null || variedade.Excluido) return false;

            variedade.Excluido = true;
            variedade.Ativo = false;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> InativarAsync(Guid id)
        {
            var entity = await _context.Culturas.FindAsync(id);
            if (entity == null)
                return false;

            entity.Ativo = false;
            _context.Entry(entity).State = EntityState.Modified;
            var retorno = await _context.SaveChangesAsync();
            return retorno > 0;
        }

        public async Task<bool> AtivarAsync(Guid id)
        {
            var entity = await _context.Culturas.FindAsync(id);
            if (entity == null)
                return false;

            entity.Ativo = true;
            _context.Entry(entity).State = EntityState.Modified;
            var retorno = await _context.SaveChangesAsync();
            return retorno > 0;
        }
    }
}

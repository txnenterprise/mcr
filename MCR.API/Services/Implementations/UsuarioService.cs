using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MCR.API.Entities;
using MCR.API.Repository;
using MCR.API.Services.Interfaces;
using MCR.API.Shared.Extensions;

namespace MCR.API.Services.Implementations
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<UsuarioEntity> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;
        private readonly DbContextMCR _context;
        private readonly IUsuarioEstruturaNegocioService _usuarioEstruturaNegocioService;
        private readonly IValidacaoLimiteService _validacaoLimiteService;
        private readonly ILogger<UsuarioService> _logger;

        public UsuarioService(
            IHttpContextAccessor httpContextAccessor,
            UserManager<UsuarioEntity> userManager,
            RoleManager<IdentityRole<Guid>> roleManager,
            DbContextMCR context,
            IUsuarioEstruturaNegocioService usuarioEstruturaNegocioService,
            IValidacaoLimiteService validacaoLimiteService,
            ILogger<UsuarioService> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _usuarioEstruturaNegocioService = usuarioEstruturaNegocioService;
            _validacaoLimiteService = validacaoLimiteService;
            _logger = logger;
        }

        public async Task<UsuarioEntity> ObterPorIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return new UsuarioEntity { Success = false, Message = "Id do usuário não informado." };
            }

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.Id == Guid.Empty)
                return new UsuarioEntity { Success = false, Message = $"Nenhum usuário localizado para o ID {id}." };

            user.Role = await GetUserRole(user);

            return ValidateUser(user, "Obter usuário por ID.");
        }

        public async Task<IEnumerable<UsuarioEntity>> ObterTodosPaginadoAsync(string nome = null, string email = null, int page = 1, int pageSize = 20)
        {
            var permissoes = await _usuarioEstruturaNegocioService.ObterUsuarioPermissoes();

            var userQuery = _context.Usuarios.Include(x => x.UsuarioEstruturaNegocio).AsQueryable();

            if (permissoes.CorretoraIds != null && permissoes.CorretoraIds.Any())
                userQuery = userQuery.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.CorretoraId.HasValue && permissoes.CorretoraIds.Contains(p.CorretoraId.Value))).AsQueryable();

            if (permissoes.CanalIds != null && permissoes.CanalIds.Any())
                userQuery = userQuery.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.CanalId.HasValue && permissoes.CanalIds.Contains(p.CanalId.Value))).AsQueryable();

            if (permissoes.PontoAtendimentoIds != null && permissoes.PontoAtendimentoIds.Any())
                userQuery = userQuery.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.PontoAtendimentoId.HasValue && permissoes.PontoAtendimentoIds.Contains(p.PontoAtendimentoId.Value))).AsQueryable();

            var idsPorEstrutura = await userQuery.Select(x => x.Id).ToListAsync();
            var roleAdminId = await _context.Roles.Where(r => r.Name == "Administrador").Select(r => r.Id).FirstOrDefaultAsync();
            var idsAdmin = roleAdminId != Guid.Empty
                ? await _context.UserRoles.Where(ur => ur.RoleId == roleAdminId).Select(ur => ur.UserId).ToListAsync()
                : new List<Guid>();
            var todosIds = idsPorEstrutura.Union(idsAdmin).Distinct().ToList();

            if (_httpContextAccessor.IsConsultor())
            {
                var roleCorretorId = await _context.Roles.Where(r => r.Name == "Corretor").Select(r => r.Id).FirstOrDefaultAsync();
                var roleAssistenteId = await _context.Roles.Where(r => r.Name == "Assistente").Select(r => r.Id).FirstOrDefaultAsync();
                var idsCorretor = roleCorretorId != Guid.Empty ? await _context.UserRoles.Where(ur => ur.RoleId == roleCorretorId).Select(ur => ur.UserId).ToListAsync() : new List<Guid>();
                var idsAssistente = roleAssistenteId != Guid.Empty ? await _context.UserRoles.Where(ur => ur.RoleId == roleAssistenteId).Select(ur => ur.UserId).ToListAsync() : new List<Guid>();
                todosIds = todosIds.Union(idsCorretor).Union(idsAssistente).Distinct().ToList();
            }

            userQuery = _context.Usuarios
                .Include(x => x.UsuarioEstruturaNegocio).ThenInclude(en => en.Corretora)
                .Include(x => x.UsuarioEstruturaNegocio).ThenInclude(en => en.Canal)
                .Include(x => x.UsuarioEstruturaNegocio).ThenInclude(en => en.PontoAtendimento)
                .Include(x => x.UsuarioCanal).ThenInclude(uc => uc.Canal)
                .Include(x => x.UsuarioPontoAtendimento).ThenInclude(up => up.PontoAtendimento)
                .AsNoTracking()
                .AsSplitQuery()
                .Where(x => todosIds.Contains(x.Id))
                .OrderBy(x => x.Name);

            if (!string.IsNullOrWhiteSpace(nome))
                userQuery = userQuery.Where(x => x.Name.Contains(nome));

            if (!string.IsNullOrWhiteSpace(email))
                userQuery = userQuery.Where(x => x.Email.Contains(email));

            var usersList = await userQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            if (usersList == null || usersList.Count == 0)
                return new List<UsuarioEntity> { new UsuarioEntity { Success = false, Message = "Nenhum usuário cadastrado." } };

            foreach (var user in usersList)
            {
                user.Role = await GetUserRole(user);
                user.Success = true;
                user.Message = "Sucesso";
            }
            return usersList;
        }

        /// <summary>
        /// Listagem do grid /Usuario: paginação real no banco (filtro de perfil e de criador
        /// aplicados ANTES do Skip/Take), ordenação estável por nome e apenas UMA linha de
        /// estrutura por usuário para exibição (sem Include das coleções inteiras).
        /// </summary>
        public async Task<IEnumerable<UsuarioEntity>> ObterUsuariosGridPaginadoAsync(string nome = null, string email = null, ICollection<string> perfisPermitidos = null, Guid? criadorId = null, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var permissoes = await _usuarioEstruturaNegocioService.ObterUsuarioPermissoes();

            var idsQuery = _context.Usuarios.AsNoTracking().AsQueryable();
            if (permissoes.CorretoraIds != null && permissoes.CorretoraIds.Any())
                idsQuery = idsQuery.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.CorretoraId.HasValue && permissoes.CorretoraIds.Contains(p.CorretoraId.Value)));
            if (permissoes.CanalIds != null && permissoes.CanalIds.Any())
                idsQuery = idsQuery.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.CanalId.HasValue && permissoes.CanalIds.Contains(p.CanalId.Value)));
            if (permissoes.PontoAtendimentoIds != null && permissoes.PontoAtendimentoIds.Any())
                idsQuery = idsQuery.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.PontoAtendimentoId.HasValue && permissoes.PontoAtendimentoIds.Contains(p.PontoAtendimentoId.Value)));

            var todosIds = await idsQuery.Select(x => x.Id).Distinct().ToListAsync();

            var roleAdminId = await _context.Roles.AsNoTracking().Where(r => r.Name == "Administrador").Select(r => r.Id).FirstOrDefaultAsync();
            if (roleAdminId != Guid.Empty)
            {
                var idsAdmin = await _context.UserRoles.AsNoTracking().Where(ur => ur.RoleId == roleAdminId).Select(ur => ur.UserId).ToListAsync();
                todosIds = todosIds.Union(idsAdmin).Distinct().ToList();
            }

            if (_httpContextAccessor.IsConsultor())
            {
                var roleCorretorId = await _context.Roles.AsNoTracking().Where(r => r.Name == "Corretor").Select(r => r.Id).FirstOrDefaultAsync();
                var roleAssistenteId = await _context.Roles.AsNoTracking().Where(r => r.Name == "Assistente").Select(r => r.Id).FirstOrDefaultAsync();
                if (roleCorretorId != Guid.Empty)
                    todosIds = todosIds.Union(await _context.UserRoles.AsNoTracking().Where(ur => ur.RoleId == roleCorretorId).Select(ur => ur.UserId).ToListAsync()).Distinct().ToList();
                if (roleAssistenteId != Guid.Empty)
                    todosIds = todosIds.Union(await _context.UserRoles.AsNoTracking().Where(ur => ur.RoleId == roleAssistenteId).Select(ur => ur.UserId).ToListAsync()).Distinct().ToList();
            }

            if (perfisPermitidos != null)
            {
                if (perfisPermitidos.Count == 0)
                    return new List<UsuarioEntity>();

                var roleIds = await _context.Roles.AsNoTracking()
                    .Where(r => perfisPermitidos.Contains(r.Name))
                    .Select(r => r.Id).ToListAsync();
                var idsPorPerfil = await _context.UserRoles.AsNoTracking()
                    .Where(ur => roleIds.Contains(ur.RoleId))
                    .Select(ur => ur.UserId).Distinct().ToListAsync();
                todosIds = todosIds.Intersect(idsPorPerfil).ToList();
            }

            var query = _context.Usuarios.AsNoTracking().Where(x => todosIds.Contains(x.Id));

            if (!string.IsNullOrWhiteSpace(nome))
                query = query.Where(x => x.Name.Contains(nome));

            if (!string.IsNullOrWhiteSpace(email))
                query = query.Where(x => x.Email.Contains(email));

            if (criadorId.HasValue)
            {
                var criador = criadorId.Value;
                query = query.Where(x => x.UsuarioEstruturaNegocio.Any(e => e.UsuarioCriadorId == criador));
            }

            var totalItens = await query.CountAsync();
            var totalPaginas = (int)Math.Ceiling(totalItens / (double)pageSize);

            var usersList = await query
                .OrderBy(x => x.Name)
                .Select(x => new UsuarioEntity
                {
                    Id = x.Id,
                    Name = x.Name,
                    UserName = x.UserName,
                    Email = x.Email,
                    PhoneNumber = x.PhoneNumber,
                    Document = x.Document,
                    EmailConfirmed = x.EmailConfirmed,
                    PhoneNumberConfirmed = x.PhoneNumberConfirmed,
                    TwoFactorEnabled = x.TwoFactorEnabled,
                    LockoutEnabled = x.LockoutEnabled,
                    LockoutEnd = x.LockoutEnd,
                    AccessFailedCount = x.AccessFailedCount,
                    MustChangePassword = x.MustChangePassword
                })
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            if (usersList.Count == 0)
                return usersList;

            var pageIds = usersList.Select(u => u.Id).ToList();

            // Roles em uma única consulta (sem N+1)
            var rolePairs = await _context.UserRoles.AsNoTracking()
                .Where(ur => pageIds.Contains(ur.UserId))
                .Join(_context.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .ToListAsync();
            var rolePorUsuario = rolePairs.GroupBy(p => p.UserId).ToDictionary(g => g.Key, g => g.First().Name);

            // UMA linha de estrutura por usuário (para Corretora/Canal/PA do grid)
            var estruturas = await _context.UsuarioEstruturaNegocio.AsNoTracking()
                .Where(e => pageIds.Contains(e.UsuarioId) && e.Ativo && !e.Excluido)
                .Select(e => new
                {
                    e.UsuarioId,
                    CorretoraNome = e.Corretora != null ? e.Corretora.NomeFantasia : null,
                    CanalNome = e.Canal != null ? (e.Canal.RazaoSocial ?? e.Canal.NomeFantasia) : null,
                    e.PontoAtendimentoId,
                    PaNome = e.PontoAtendimento != null ? e.PontoAtendimento.NomeFantasia : null
                })
                .ToListAsync();

            foreach (var user in usersList)
            {
                user.Role = rolePorUsuario.TryGetValue(user.Id, out var roleNome) ? roleNome : string.Empty;
                user.Success = true;
                user.Message = "Sucesso";
                user.TotalItems = totalItens;
                user.TotalPages = totalPaginas;

                var linhas = estruturas.Where(e => e.UsuarioId == user.Id).ToList();
                var paIds = linhas.Where(e => e.PontoAtendimentoId.HasValue).Select(e => e.PontoAtendimentoId!.Value).Distinct().ToList();
                var paDisplay = paIds.Count == 0
                    ? string.Empty
                    : paIds.Count == 1
                        ? (linhas.FirstOrDefault(e => e.PontoAtendimentoId == paIds[0])?.PaNome ?? string.Empty)
                        : $"Múltiplos ({paIds.Count})";

                user.UsuarioEstruturaNegocio = new List<UsuarioEstruturaNegocioEntity>
                {
                    new UsuarioEstruturaNegocioEntity
                    {
                        UsuarioId = user.Id,
                        UsuarioCriadorId = user.Id,
                        Corretora = linhas.FirstOrDefault(e => e.CorretoraNome != null)?.CorretoraNome != null
                            ? new CorretoraEntity { NomeFantasia = linhas.First(e => e.CorretoraNome != null).CorretoraNome }
                            : null,
                        Canal = linhas.FirstOrDefault(e => e.CanalNome != null)?.CanalNome != null
                            ? new CanalEntity { RazaoSocial = linhas.First(e => e.CanalNome != null).CanalNome }
                            : null,
                        PontoAtendimento = string.IsNullOrEmpty(paDisplay)
                            ? null
                            : new PontoAtendimentoEntity { NomeFantasia = paDisplay }
                    }
                };
            }

            return usersList;
        }

        public async Task<List<(Guid Id, string Nome)>> ObterConsultoresParaVinculoAsync()
        {
            var roleId = await _context.Roles.AsNoTracking().Where(r => r.Name == "Consultor").Select(r => r.Id).FirstOrDefaultAsync();
            if (roleId == Guid.Empty) return new List<(Guid, string)>();

            var permissoes = await _usuarioEstruturaNegocioService.ObterUsuarioPermissoes();

            var query = _context.Usuarios.AsNoTracking()
                .Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));

            if (permissoes.CorretoraIds != null && permissoes.CorretoraIds.Any())
                query = query.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.CorretoraId.HasValue && permissoes.CorretoraIds.Contains(p.CorretoraId.Value)));

            if (permissoes.CanalIds != null && permissoes.CanalIds.Any())
                query = query.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.CanalId.HasValue && permissoes.CanalIds.Contains(p.CanalId.Value)));

            if (permissoes.PontoAtendimentoIds != null && permissoes.PontoAtendimentoIds.Any())
                query = query.Where(x => x.UsuarioEstruturaNegocio.Any(p => p.PontoAtendimentoId.HasValue && permissoes.PontoAtendimentoIds.Contains(p.PontoAtendimentoId.Value)));

            var consultores = await query
                .OrderBy(u => u.Name)
                .Select(u => new { u.Id, Nome = u.Name ?? u.UserName })
                .ToListAsync();

            return consultores.Select(c => (c.Id, c.Nome ?? string.Empty)).ToList();
        }

        public async Task<UsuarioEntity> CadastrarAsync(UsuarioEntity entity, string password, string role)
        {
            entity.Password = password;
            entity.ConfirmPassword = password;
            entity.Role = role;

            return await Create(entity, true);
        }

        public async Task<UsuarioEntity> AtualizarAsync(UsuarioEntity entity)
        {
            var validation = ValidateUser(entity, "Atualizar", null);
            if (!validation.Success)
                return validation;

            var getUser = await FindByEmailAsync(entity.Email);
            if (getUser == null || getUser.Id == Guid.Empty)
                return new UsuarioEntity { Success = false, Message = $"Nenhum usuário localizado para o e-mail {entity.Email}." };

            entity.Document = string.IsNullOrEmpty(entity.Document) ? "Não informado" : entity.Document;
            entity.PhoneNumber = string.IsNullOrEmpty(entity.PhoneNumber) ? "Não informado" : entity.PhoneNumber;

            getUser.Name = entity.Name;
            getUser.UserName = entity.Email;
            getUser.Email = entity.Email;

            await _userManager.RemoveFromRoleAsync(getUser, getUser.Role);
            getUser.Role = entity.Role;
            await _userManager.AddToRoleAsync(getUser, getUser.Role);

            var result = await _userManager.UpdateAsync(getUser);
            return ValidateUser(getUser, "Atualizar", result);
        }

        /// <summary>
        /// Persiste a EstruturaNegocio submetida no cadastro de usuário.
        /// Corrige o drift em que /Usuario/Registrar só criava o usuário Identity e nunca salvava a corretora.
        /// </summary>
        public async Task<(bool Sucesso, string Mensagem)> SalvarEstruturaInicialAsync(Guid usuarioId, IList<MCR.API.Entities.UsuarioEstruturaNegocioDTO> linhas, Guid? vinculoLiderId = null)
        {
            if (usuarioId == Guid.Empty)
                return (false, "Usuário não identificado.");

            if (linhas == null || linhas.Count == 0)
                return (false, "Estrutura de negócios vazia — informe ao menos um vínculo de Corretora, Canal e Ponto de Atendimento.");

            foreach (var linha in linhas)
            {
                if (!linha.CorretoraId.HasValue || !linha.CanalId.HasValue || !linha.PontoAtendimentoId.HasValue)
                    return (false, "Toda linha da Estrutura de Negócios deve ter Corretora, Canal e Ponto de Atendimento — vínculo com '*' não é mais permitido.");
            }

            var criadorClaim = _httpContextAccessor.HttpContext?.User?
                .FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var criadorId = Guid.TryParse(criadorClaim, out var cid) ? cid : usuarioId;

            // Líder do vínculo hierárquico: consultor selecionado no cadastro de assistente,
            // senão o próprio usuário logado (criador).
            var liderId = vinculoLiderId ?? criadorId;

            var entidades = linhas.Select(l => new UsuarioEstruturaNegocioEntity
            {
                Id = Guid.NewGuid(),
                UsuarioId = usuarioId,
                CorretoraId = l.CorretoraId!.Value,
                CanalId = l.CanalId!.Value,
                PontoAtendimentoId = l.PontoAtendimentoId!.Value,
                UsuarioCriadorId = liderId,
                Ativo = true,
                Excluido = false
            }).ToList();

            _context.UsuarioEstruturaNegocio.AddRange(entidades);

            // Vínculo hierárquico explícito (líder → subordinado) em UsuariosCanal —
            // usado para validar quem pode editar quem e para exibir a hierarquia na grid.
            var canalVinculo = linhas.First().CanalId!.Value;
            var vinculoExiste = await _context.UsuariosCanal
                .AnyAsync(v => v.UsuarioId == liderId && v.LideradoId == usuarioId && !v.Excluido);
            if (!vinculoExiste)
            {
                _context.UsuariosCanal.Add(new UsuarioCanalEntity
                {
                    Id = Guid.NewGuid(),
                    UsuarioId = liderId,
                    LideradoId = usuarioId,
                    CanalId = canalVinculo,
                    Ativo = true,
                    Excluido = false
                });
            }

            var retorno = await _context.SaveChangesAsync();

            if (retorno > 0)
                return (true, string.Empty);

            return (false, "Não foi possível salvar a estrutura de negócios do usuário.");
        }

        public async Task<bool> BloquearAsync(string userId)
        {
            _logger.LogInformation("Tentando bloquear usuário {UserId}", userId);

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("BloquearAsync chamado com userId vazio");
                return false;
            }

            var existingUser = await _userManager.FindByIdAsync(userId);
            if (existingUser == null)
            {
                _logger.LogWarning("Usuário {UserId} não encontrado para bloqueio", userId);
                return false;
            }

            _logger.LogInformation("Usuário {UserId} encontrado. Email: {Email}. Aplicando LockoutEnabled=true", userId, existingUser.Email);

            var enableResult = await _userManager.SetLockoutEnabledAsync(existingUser, true);
            if (!enableResult.Succeeded)
            {
                _logger.LogError("Falha ao setar LockoutEnabled=true para usuário {UserId}. Erros: {Errors}",
                    userId, string.Join(", ", enableResult.Errors.Select(e => e.Description)));
                return false;
            }

            _logger.LogInformation("Aplicando SetLockoutEndDateAsync com DateTimeOffset.MaxValue para usuário {UserId}", userId);
            var lockoutResult = await _userManager.SetLockoutEndDateAsync(existingUser, DateTimeOffset.MaxValue);
            if (!lockoutResult.Succeeded)
            {
                _logger.LogError("Falha ao setar LockoutEndDate para usuário {UserId}. Erros: {Errors}",
                    userId, string.Join(", ", lockoutResult.Errors.Select(e => e.Description)));
                return false;
            }

            _logger.LogInformation("Usuário {UserId} bloqueado com sucesso", userId);
            return true;
        }

        public async Task<bool> DesbloquearAsync(string userId)
        {
            _logger.LogInformation("Tentando desbloquear usuário {UserId}", userId);

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("DesbloquearAsync chamado com userId vazio");
                return false;
            }

            var existingUser = await _userManager.FindByIdAsync(userId);
            if (existingUser == null)
            {
                _logger.LogWarning("Usuário {UserId} não encontrado para desbloqueio", userId);
                return false;
            }

            _logger.LogInformation("Limpando LockoutEnd para usuário {UserId}", userId);
            await _userManager.SetLockoutEndDateAsync(existingUser, null);

            _logger.LogInformation("Aplicando LockoutEnabled=false para usuário {UserId}", userId);
            var result = await _userManager.SetLockoutEnabledAsync(existingUser, false);
            if (!result.Succeeded)
            {
                _logger.LogError("Falha ao desbloquear usuário {UserId}. Erros: {Errors}",
                    userId, string.Join(", ", result.Errors.Select(e => e.Description)));
                return false;
            }

            _logger.LogInformation("Usuário {UserId} desbloqueado com sucesso", userId);
            return true;
        }

        public async Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
        {
            if (string.IsNullOrEmpty(userId))
                return false;

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            var changePasswordResult = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            return changePasswordResult.Succeeded;
        }

        private async Task<UsuarioEntity> Create(UsuarioEntity user, bool checkPassword = true)
        {
            var validation = ValidateUser(user, "Cadastrar", null);
            try
            {
                if (!validation.Success)
                    return validation;

                if (checkPassword)
                {
                    if (user.Password != user.ConfirmPassword)
                    {
                        user.Success = false;
                        user.Message = "Os campos de senha precisam ser iguais.";
                        return user;
                    }
                }

                user.Document = string.IsNullOrEmpty(user.Document) ? "Não informado" : user.Document;
                user.PhoneNumber = string.IsNullOrEmpty(user.PhoneNumber) ? "Não informado" : user.PhoneNumber;
                user.EmailConfirmed = true;
                user.PhoneNumberConfirmed = true;
                user.MustChangePassword = true;
                user.Id = Guid.NewGuid();
                user.TwoFactorEnabled = true;
                user.LockoutEnabled = true;
                user.AccessFailedCount = 10;
                var result = checkPassword
                             ? await _userManager.CreateAsync(user, user.Password)
                             : await _userManager.CreateAsync(user);

                var validationResult = ValidateUser(user, "Cadastrar", result);
                if (!validationResult.Success)
                    return validation;

                var roleResult = await _userManager.AddToRoleAsync(user, user.Role);
                var validationRoleResult = ValidateUser(user, "Cadastrar", roleResult);

                if (!validationRoleResult.Success)
                {
                    await _userManager.DeleteAsync(user);
                    return validationRoleResult;
                }

                string userId = user.Id.ToString();
                await _context.Database.ExecuteSqlRawAsync(@$"UPDATE public.""AspNetUsers"" SET ""LockoutEnabled"" = false, ""AccessFailedCount"" = 0, ""TwoFactorEnabled"" = false WHERE ""Id"" = '{userId}'");

                user.Success = true;
                user.Message = "Usuário cadastrado com sucesso!";
            }
            catch (Exception ex)
            {
                throw;
            }
            return user;
        }

        private UsuarioEntity ValidateUser(UsuarioEntity user, string action, IdentityResult identityResult = null)
        {
            if (user == null)
            {
                return new UsuarioEntity { Success = false, Message = "Usuário não informado." };
            }

            if (identityResult != null)
            {
                if (!identityResult.Succeeded)
                {
                    if (identityResult.Errors != null && identityResult.Errors.Any())
                    {
                        user.Success = false;
                        user.Message = $"Usuário - Erro na ação {action}. Detalhes: {string.Join(", ", identityResult.Errors.Select(c => c.Description))}";
                        return user;
                    }
                    else
                    {
                        user.Success = false;
                        user.Message = $"Usuário - Erro na ação {action} (erro desconhecido).";
                        return user;
                    }
                }
            }

            user.Success = true;
            user.Message = $"Usuário - Sucesso na ação {action}!";
            return user;
        }

        private async Task<string> GetUserRole(UsuarioEntity user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Count > 0)
                return roles[0];

            return string.Empty;
        }

        private async Task<UsuarioEntity> FindByEmailAsync(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                return new UsuarioEntity { Success = false, Message = "E-mail do usuário não informado." };
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || user.Id == Guid.Empty)
                return new UsuarioEntity { Success = false, Message = $"Nenhum usuário localizado para o e-mail {email}." };

            user.Role = await GetUserRole(user);

            return ValidateUser(user, "Obter Usuário por E-Mail");
        }

        public async Task<(bool Sucesso, string Mensagem)> AlterarUsuarioAsync(MCR.API.Usuario.Domain.DTO.UsuarioAlterarDTO model, Guid usuarioCriadorId)
        {
            try
            {
                if (Guid.TryParse(model.Id, out var userId))
                {
                    if (_context.Usuarios.Any(x => x.Email == model.Email && x.Id != userId))
                        return (false, $"O e-mail {model.Email} já está cadastrado para outro usuário.");

                    var existing = await _userManager.FindByIdAsync(userId.ToString());
                    if (existing == null)
                        return (false, "Usuário não encontrado.");

                    existing.Name = model.Nome;
                    existing.Email = model.Email;
                    existing.UserName = model.Email;
                    existing.PhoneNumber = model.PhoneNumber ?? string.Empty;
                    existing.Document = model.Document ?? string.Empty;
                    existing.Role = model.PerfilAcesso;

                    var result = await _userManager.UpdateAsync(existing);
                    if (result.Succeeded)
                    {
                    // Só altera EstruturaNegocio se veio preenchido no formulário
                    if (model.EstruturaNegocio != null)
                    {
                        // '*' proibido: toda linha da estrutura deve ter Corretora, Canal e PA
                        foreach (var linha in model.EstruturaNegocio)
                        {
                            if (!linha.CorretoraId.HasValue || !linha.CanalId.HasValue || !linha.PontoAtendimentoId.HasValue)
                                return (false, "Toda linha da Estrutura de Negócios deve ter Corretora, Canal e Ponto de Atendimento — vínculo com '*' não é mais permitido.");
                        }

                        // PA iguais: mesma corretora + mesmo PA não pode se repetir
                        if (model.EstruturaNegocio.GroupBy(l => new { l.CorretoraId, l.PontoAtendimentoId }).Any(g => g.Count() > 1))
                            return (false, "Ponto de Atendimento repetido na Estrutura de Negócios — cada PA pode ser vinculado apenas uma vez por corretora.");

                        // Valida limite de usuários do plano por corretora-alvo da nova estrutura
                        var corretorasAlvo = model.EstruturaNegocio
                            .Where(item => item.CorretoraId.HasValue)
                            .Select(item => item.CorretoraId!.Value)
                            .Distinct()
                            .ToList();

                        foreach (var corretoraId in corretorasAlvo)
                        {
                            var (limiteOk, limiteMsg) = await _validacaoLimiteService.ValidarLimiteUsuariosAsync(corretoraId, userId);
                            if (!limiteOk)
                                return (false, limiteMsg ?? "Limite de usuários do plano atingido.");

                            // Máx. de PA vinculados do plano (por corretora)
                            var pasDaCorretora = model.EstruturaNegocio
                                .Where(l => l.CorretoraId == corretoraId && l.PontoAtendimentoId.HasValue)
                                .Select(l => l.PontoAtendimentoId!.Value)
                                .ToList();
                            var (paOk, paMsg) = await _validacaoLimiteService.ValidarLimitePAsVinculadosAsync(corretoraId, pasDaCorretora);
                            if (!paOk)
                                return (false, paMsg ?? "Limite de pontos de atendimento do plano atingido.");
                        }

                        // Remove estruturas antigas
                        var antigas = _context.UsuarioEstruturaNegocio
                            .Where(x => x.UsuarioId == userId).ToList();
                        _context.UsuarioEstruturaNegocio.RemoveRange(antigas);

                            // Cria novas estruturas a partir do formulário
                            if (model.EstruturaNegocio.Any())
                            {
                                var novas = model.EstruturaNegocio.Select(item => new MCR.API.Entities.UsuarioEstruturaNegocioEntity
                                {
                                    Id = Guid.NewGuid(),
                                    UsuarioCriadorId = usuarioCriadorId,
                                    UsuarioId = userId,
                                    CorretoraId = item.CorretoraId,
                                    CanalId = item.CanalId,
                                    PontoAtendimentoId = item.PontoAtendimentoId,
                                    Ativo = true,
                                    Excluido = false
                                }).ToList();
                                _context.UsuarioEstruturaNegocio.AddRange(novas);
                            }
                        }

                        await _context.SaveChangesAsync();
                        return (true, "Usuário alterado com sucesso!");
                    }

                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return (false, $"Erro ao alterar: {errors}");
                }
                return (false, "ID do usuário inválido.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Canais da estrutura de negócios do usuário (para filtros de tela).
        /// </summary>
        public async Task<List<Guid>> ObterCanaisDoUsuarioAsync(Guid usuarioId)
        {
            return await _context.UsuarioEstruturaNegocio
                .Where(e => e.UsuarioId == usuarioId && e.CanalId.HasValue && !e.Excluido)
                .Select(e => e.CanalId!.Value)
                .Distinct()
                .ToListAsync();
        }

        /// <summary>
        /// Regra: só é possível editar quem está ABAIXO na hierarquia
        /// (Administrador → Corretor → Gestor do Canal → Consultor → Assistente)
        /// e, para não-admin, apenas quem é líder via UsuariosCanal, criado por mim,
        /// ou está no mesmo canal.
        /// </summary>
        public async Task<bool> PodeEditarUsuarioAsync(Guid usuarioAlvoId, Guid usuarioLogadoId)
        {
            if (usuarioAlvoId == usuarioLogadoId)
                return true; // pode editar o próprio cadastro

            var alvo = await _userManager.FindByIdAsync(usuarioAlvoId.ToString());
            var logado = await _userManager.FindByIdAsync(usuarioLogadoId.ToString());
            if (alvo == null || logado == null)
                return false;

            var perfilLogado = await GetUserRole(logado);
            var perfilAlvo = await GetUserRole(alvo);

            if (perfilLogado == "Administrador")
                return true;

            static int Rank(string? p) => p switch
            {
                "Administrador" => 0,
                "Corretor" => 1,
                "Gestor do Canal" => 2,
                "Consultor" => 3,
                "Assistente" => 4,
                _ => 99
            };

            // Estritamente abaixo na hierarquia
            if (Rank(perfilAlvo) <= Rank(perfilLogado))
                return false;

            // Vínculo explícito: sou o líder dele em UsuariosCanal
            var souLider = await _context.UsuariosCanal
                .AnyAsync(v => v.UsuarioId == usuarioLogadoId && v.LideradoId == usuarioAlvoId && !v.Excluido);
            if (souLider)
                return true;

            // Ou foi criado por mim (estrutura)
            var criadoPorMim = await _context.UsuarioEstruturaNegocio
                .AnyAsync(e => e.UsuarioId == usuarioAlvoId && e.UsuarioCriadorId == usuarioLogadoId);
            if (criadoPorMim)
                return true;

            // Ou está no mesmo canal
            var canaisAlvo = await ObterCanaisDoUsuarioAsync(usuarioAlvoId);
            var canaisLogado = await ObterCanaisDoUsuarioAsync(usuarioLogadoId);
            return canaisAlvo.Any(c => canaisLogado.Contains(c));
        }
    }
}

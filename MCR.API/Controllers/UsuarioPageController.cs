using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MCR.API.Entities;
using MCR.API.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MCR.API.Controllers
{
    [Authorize(Roles = "Administrador, Corretor, Gestor do Canal, Consultor")]
    [Route("Usuario")]
    public class UsuarioPageController : Controller
    {
        private readonly IUsuarioService _usuarioService;
        private readonly IValidacaoLimiteService _validacaoLimiteService;
        private readonly IUsuarioEstruturaNegocioService _estruturaService;
        private readonly UserManager<UsuarioEntity> _userManager;
        private readonly ILogger<UsuarioPageController> _logger;

        public UsuarioPageController(IUsuarioService usuarioService, IValidacaoLimiteService validacaoLimiteService, IUsuarioEstruturaNegocioService estruturaService, UserManager<UsuarioEntity> userManager, ILogger<UsuarioPageController> logger)
        {
            _usuarioService = usuarioService;
            _validacaoLimiteService = validacaoLimiteService;
            _estruturaService = estruturaService;
            _userManager = userManager;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string pesquisaNome, string pesquisaEmail, int page = 1, int pageSize = 10)
        {
            var perfilLogado = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            var perfisPermitidos = ObterPerfisPermitidos(perfilLogado);

            // Consultor: vê APENAS os assistentes que ele próprio criou (vínculo criador → assistente)
            Guid? criadorId = null;
            if (perfilLogado == "Consultor")
            {
                var meuIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (Guid.TryParse(meuIdClaim, out var meuId))
                    criadorId = meuId;
                else
                    perfisPermitidos = new List<string>();
            }

            if (page < 1) page = 1;
            if (!new[] { 10, 20, 50, 100 }.Contains(pageSize)) pageSize = 10;

            var retorno = (await _usuarioService.ObterUsuariosGridPaginadoAsync(pesquisaNome, pesquisaEmail, perfisPermitidos, criadorId, page, pageSize)).ToList();

            // Página além do fim (ex.: após excluir o último item): volta até encontrar itens
            while (retorno.Count == 0 && page > 1)
            {
                page--;
                retorno = (await _usuarioService.ObterUsuariosGridPaginadoAsync(pesquisaNome, pesquisaEmail, perfisPermitidos, criadorId, page, pageSize)).ToList();
            }

            var totalRegistros = retorno.FirstOrDefault()?.TotalItems ?? 0;
            var totalPaginas = retorno.FirstOrDefault()?.TotalPages ?? 0;

            var lista = retorno.Select(u =>
            {
                var en = u.UsuarioEstruturaNegocio?.FirstOrDefault();
                return new Models.ViewModels.UsuarioListItem
                {
                    Id = u.Id.ToString(),
                    Nome = u.Name ?? u.UserName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    Document = u.Document,
                    Bloqueado = u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd > System.DateTimeOffset.UtcNow,
                    PerfilAcesso = u.Role,
                    Corretora = en?.Corretora?.NomeFantasia ?? string.Empty,
                    Canal = en?.Canal?.RazaoSocial ?? en?.Canal?.NomeFantasia ?? string.Empty,
                    PontoAtendimento = en?.PontoAtendimento?.NomeFantasia ?? string.Empty
                };
            }).ToList();

            ViewBag.PesquisaNome = pesquisaNome;
            ViewBag.PesquisaEmail = pesquisaEmail;
            ViewBag.PaginaAtual = page;

            var model = new Models.ViewModels.UsuarioModel
            {
                ListaUsuarios = lista,
                PesquisaNome = pesquisaNome,
                PesquisaEmail = pesquisaEmail,
                PaginaAtual = page,
                TotalPaginas = totalPaginas,
                TotalRegistros = totalRegistros,
                PageSize = pageSize
            };

            return View("~/Views/Usuario/Index.cshtml", model);
        }

        [HttpGet("Cadastrar")]
        public IActionResult Cadastrar() => View("~/Views/Usuario/Cadastrar.cshtml");

        [HttpPost("Registrar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(MCR.API.Entities.UsuarioCadastroDTO model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return Json(new { success = false, message = "Verifique os campos obrigatórios." });

                // ===== Regras de criação por perfil =====
                var perfilLogado = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
                var perfisCriaveis = ObterPerfisCriaveis(perfilLogado);
                if (!perfisCriaveis.Contains(model.PerfilAcesso))
                    return Json(new { success = false, message = $"O perfil \"{perfilLogado}\" não pode criar usuários com o perfil \"{model.PerfilAcesso}\"." });

                // Corretor: só pode vincular usuários aos canais que são dele
                var linhasIni = model.EstruturaNegocio ?? new List<MCR.API.Entities.UsuarioEstruturaNegocioDTO>();
                if (perfilLogado == "Corretor" && linhasIni.Any())
                {
                    var (_, meusCanais, _) = await _estruturaService.ObterUsuarioPermissoes();
                    var canaisDoCorretor = meusCanais ?? new List<Guid>();
                    if (linhasIni.Any(l => l.CanalId.HasValue && !canaisDoCorretor.Contains(l.CanalId.Value)))
                        return Json(new { success = false, message = "Corretor só pode vincular usuários aos canais que são seus (conforme sua estrutura de negócios)." });
                }

                // '*' proibido: toda linha da estrutura deve ter Corretora, Canal e PA
                var linhas = model.EstruturaNegocio ?? new List<MCR.API.Entities.UsuarioEstruturaNegocioDTO>();
                foreach (var linha in linhas)
                {
                    if (!linha.CorretoraId.HasValue || !linha.CanalId.HasValue || !linha.PontoAtendimentoId.HasValue)
                        return Json(new { success = false, message = "Toda linha da Estrutura de Negócios deve ter Corretora, Canal e Ponto de Atendimento — vínculo com '*' não é mais permitido." });
                }

                // PA iguais: mesma corretora + mesmo PA não pode se repetir
                if (linhas.GroupBy(l => new { l.CorretoraId, l.PontoAtendimentoId }).Any(g => g.Count() > 1))
                    return Json(new { success = false, message = "Ponto de Atendimento repetido na Estrutura de Negócios — cada PA pode ser vinculado apenas uma vez por corretora." });

                // Fallback: selects habilitados enviam Default* — monta a linha única se nenhuma linha foi adicionada
                if (!linhas.Any() && model.DefaultCorretoraId.HasValue && model.DefaultCanalId.HasValue && model.DefaultPontoAtendimentoId.HasValue)
                {
                    linhas.Add(new MCR.API.Entities.UsuarioEstruturaNegocioDTO
                    {
                        CorretoraId = model.DefaultCorretoraId.Value,
                        CanalId = model.DefaultCanalId.Value,
                        PontoAtendimentoId = model.DefaultPontoAtendimentoId.Value
                    });
                }

                if (!linhas.Any())
                    return Json(new { success = false, message = "Informe ao menos um vínculo de Corretora, Canal e Ponto de Atendimento — a estrutura de negócios é obrigatória no cadastro." });

                // Regra: cadastro de usuário exige corretora com plano configurado
                var corretorasAlvo = linhas
                    .Select(e => e.CorretoraId!.Value)
                    .Distinct()
                    .ToList();

                foreach (var corretoraId in corretorasAlvo)
                {
                    var (limiteOk, limiteMsg) = await _validacaoLimiteService.ValidarLimiteUsuariosAsync(corretoraId);
                    if (!limiteOk)
                        return Json(new { success = false, message = limiteMsg ?? "Limite de usuários do plano atingido." });

                    // Máx. de PA vinculados do plano (por corretora)
                    var pasDaCorretora = linhas
                        .Where(l => l.CorretoraId == corretoraId && l.PontoAtendimentoId.HasValue)
                        .Select(l => l.PontoAtendimentoId!.Value)
                        .ToList();
                    var (paOk, paMsg) = await _validacaoLimiteService.ValidarLimitePAsVinculadosAsync(corretoraId, pasDaCorretora);
                    if (!paOk)
                        return Json(new { success = false, message = paMsg ?? "Limite de pontos de atendimento do plano atingido." });
                }

                var entity = new MCR.API.Entities.UsuarioEntity
                {
                    UserName = model.Email,
                    Email = model.Email,
                    Name = model.Nome,
                    Document = model.Document,
                    PhoneNumber = model.PhoneNumber,
                    Role = model.PerfilAcesso,
                    LoginProvider = "Local"
                };

                // Vínculo consultor ↔ assistente (combobox exibido só para perfil Assistente)
                Guid? vinculoLider = null;
                if (model.PerfilAcesso == "Assistente")
                {
                    if (model.ConsultorVinculoId.HasValue && model.ConsultorVinculoId.Value != Guid.Empty)
                    {
                        var consultor = await _usuarioService.ObterPorIdAsync(model.ConsultorVinculoId.Value);
                        if (consultor == null || consultor.Role != "Consultor")
                            return Json(new { success = false, message = "Consultor vinculado inválido — selecione um usuário com perfil Consultor." });

                        // Para não-admin: o consultor precisa estar visível (mesmo canal)
                        if (perfilLogado != "Administrador")
                        {
                            var (_, meusCanais, _) = await _estruturaService.ObterUsuarioPermissoes();
                            var canaisDoConsultor = await _usuarioService.ObterCanaisDoUsuarioAsync(consultor.Id);
                            var podeVincular = (meusCanais ?? new List<Guid>()).Any() && canaisDoConsultor.Any(c => (meusCanais ?? new List<Guid>()).Contains(c));
                            if (!podeVincular)
                                return Json(new { success = false, message = "O consultor selecionado não está no seu canal — selecione um consultor do seu canal." });
                        }
                        vinculoLider = consultor.Id;
                    }
                    else if (perfilLogado == "Consultor")
                    {
                        // Consultor criando assistente sem escolher: vínculo consigo mesmo
                        if (Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var meuIdProprio))
                            vinculoLider = meuIdProprio;
                    }
                }

                var cadastro = await _usuarioService.CadastrarAsync(entity, model.Password, model.PerfilAcesso);

                if (cadastro.Success)
                {
                    // A corretora/estrutura SEMPRE é salva junto do cadastro (antes só criava o Identity)
                    var (estOk, estMsg) = await _usuarioService.SalvarEstruturaInicialAsync(entity.Id, linhas, vinculoLider);
                    if (!estOk)
                        return Json(new { success = false, message = "Usuário criado, mas a estrutura não foi salva: " + estMsg + " Edite o usuário para corrigir." });

                    return Json(new { success = true, message = "Usuário cadastrado com sucesso!" });
                }

                return Json(new { success = false, message = cadastro.Message ?? "Erro ao cadastrar usuário." });
            }
            catch (Exception ex)
            {
                var fullMessage = ex.Message;
                var inner = ex.InnerException;
                while (inner != null)
                {
                    fullMessage += " | Inner: " + inner.Message;
                    inner = inner.InnerException;
                }
                _logger.LogError(ex, "Erro ao cadastrar usuário");
                return Json(new { success = false, message = "Erro ao cadastrar usuário: " + fullMessage });
            }
        }

        [HttpGet("Editar/{id}")]
        public async Task<IActionResult> Editar(Guid id)
        {
            // Só pode editar quem está abaixo na hierarquia (regra do serviço)
            var meuIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(meuIdStr, out var meuId) && !await _usuarioService.PodeEditarUsuarioAsync(id, meuId))
            {
                TempData["Error"] = "Você só pode editar usuários abaixo de você na hierarquia.";
                return RedirectToAction(nameof(Index));
            }

            var usuario = await _usuarioService.ObterPorIdAsync(id);
            ViewBag.UserId = id;
            return View("~/Views/Usuario/Editar.cshtml", usuario);
        }

        [HttpPost("Alterar")]
        public async Task<IActionResult> Alterar(MCR.API.Usuario.Domain.DTO.UsuarioAlterarDTO model)
        {
            try
            {
                if (string.IsNullOrEmpty(model.PerfilAcesso))
                    return Json(new { success = false, message = "Perfil de acesso é obrigatório." });

                var usuarioId = Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

                // Só pode editar quem está abaixo na hierarquia
                if (Guid.TryParse(model.Id, out var alvoId) && !await _usuarioService.PodeEditarUsuarioAsync(alvoId, usuarioId))
                    return Json(new { success = false, message = "Você só pode editar usuários abaixo de você na hierarquia." });

                var result = await _usuarioService.AlterarUsuarioAsync(model, usuarioId);
                return Json(new { success = result.Sucesso, message = result.Mensagem });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Erro ao alterar: " + ex.Message });
            }
        }

        [HttpPost("Bloquear/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bloquear(Guid id)
        {
            _logger.LogInformation("Controller Bloquear chamado para userId {UserId}", id);
            var sucesso = await _usuarioService.BloquearAsync(id.ToString());
            if (sucesso)
            {
                _logger.LogInformation("Bloqueio bem-sucedido para userId {UserId}", id);
                TempData["Success"] = "Usuário bloqueado com sucesso.";
            }
            else
            {
                _logger.LogError("Falha ao bloquear usuário {UserId}", id);
                TempData["Error"] = "Erro ao bloquear usuário.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Bloquear/{id}")]
        public async Task<IActionResult> BloquearGet(Guid id)
        {
            _logger.LogInformation("Controller BloquearGet chamado para userId {UserId}", id);
            var sucesso = await _usuarioService.BloquearAsync(id.ToString());
            if (!sucesso)
                _logger.LogError("Falha ao bloquear usuário via GET {UserId}", id);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Desbloquear/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Desbloquear(Guid id)
        {
            _logger.LogInformation("Controller Desbloquear chamado para userId {UserId}", id);
            var sucesso = await _usuarioService.DesbloquearAsync(id.ToString());
            if (sucesso)
            {
                _logger.LogInformation("Desbloqueio bem-sucedido para userId {UserId}", id);
                TempData["Success"] = "Usuário desbloqueado com sucesso.";
            }
            else
            {
                _logger.LogError("Falha ao desbloquear usuário {UserId}", id);
                TempData["Error"] = "Erro ao desbloquear usuário.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Desbloquear/{id}")]
        public async Task<IActionResult> DesbloquearGet(Guid id)
        {
            _logger.LogInformation("Controller DesbloquearGet chamado para userId {UserId}", id);
            var sucesso = await _usuarioService.DesbloquearAsync(id.ToString());
            if (!sucesso)
                _logger.LogError("Falha ao desbloquear usuário via GET {UserId}", id);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("ChangePassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            var userId = model.UserId.HasValue && model.UserId.Value != Guid.Empty
                ? model.UserId.Value.ToString()
                : User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
                return Json(new { success = false, message = "Usuário não encontrado." });

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "Usuário não encontrado." });

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.newPass);

            if (!result.Succeeded)
                return Json(new { success = false, message = result.Errors.FirstOrDefault()?.Description ?? "Erro ao alterar a senha." });

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            return Json(new { success = true, message = "Senha alterada com sucesso!" });
        }

        public class ChangePasswordModel
        {
            public string newPass { get; set; }
            public Guid? UserId { get; set; }
        }

        private static List<string> ObterPerfisPermitidos(string? perfilLogado)
        {
            // Hierarquia: Administrador → Corretor → Gestor do Canal → Consultor → Assistente
            // Cada perfil visualiza/edita APENAS quem está abaixo dele na cadeia.
            return perfilLogado switch
            {
                "Administrador" => new List<string> { "Administrador", "Corretor", "Gestor do Canal", "Consultor", "Assistente" },
                "Corretor" => new List<string> { "Gestor do Canal", "Consultor", "Assistente" },
                "Gestor do Canal" => new List<string> { "Consultor", "Assistente" },
                "Consultor" => new List<string> { "Assistente" }, // + filtro por criador no Index
                _ => new List<string>()
            };
        }

        /// <summary>
        /// Perfis que o usuário logado PODE criar (regra de hierarquia de cadastro).
        /// </summary>
        private static List<string> ObterPerfisCriaveis(string? perfilLogado)
        {
            return perfilLogado switch
            {
                "Administrador" => new List<string> { "Administrador", "Corretor", "Gestor do Canal", "Consultor", "Assistente" },
                "Corretor" => new List<string> { "Gestor do Canal", "Consultor", "Assistente" },
                "Gestor do Canal" => new List<string> { "Consultor", "Assistente" },
                "Consultor" => new List<string> { "Assistente" },
                _ => new List<string>()
            };
        }
    }
}

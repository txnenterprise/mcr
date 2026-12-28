using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MCR.API.Entities;
using MCR.API.Models.ViewModels;

namespace MCR.API.Controllers
{
    /// <summary>
    /// Primeiro acesso: usuário criado com senha temporária é obrigado a trocar
    /// a senha (confirmando a atual) antes de usar o sistema.
    /// </summary>
    [Authorize]
    [Route("PrimeiroAcesso")]
    public class PrimeiroAcessoController : Controller
    {
        private readonly UserManager<UsuarioEntity> _userManager;
        private readonly SignInManager<UsuarioEntity> _signInManager;
        private readonly ILogger<PrimeiroAcessoController> _logger;

        public PrimeiroAcessoController(UserManager<UsuarioEntity> userManager, SignInManager<UsuarioEntity> signInManager, ILogger<PrimeiroAcessoController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Authentication", "Login");

            if (!user.MustChangePassword)
                return RedirectToAction("Index", "Dashboard");

            return View(new PrimeiroAcessoModel { Email = user.Email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(PrimeiroAcessoModel model)
        {
            _logger.LogInformation("PRIMEIRO-ACESSO POST recebido. ModelStateValido={Valido} SenhaAtualPreenchida={TemAtual} NovaPreenchida={TemNova}",
                ModelState.IsValid,
                !string.IsNullOrEmpty(model?.SenhaAtual),
                !string.IsNullOrEmpty(model?.NovaSenha));

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                _logger.LogInformation("PRIMEIRO-ACESSO POST: usuario nao localizado via claims.");
                return RedirectToAction("Authentication", "Login");
            }

            _logger.LogInformation("PRIMEIRO-ACESSO POST: usuario={Email} flag={Flag}", user.Email, user.MustChangePassword);

            if (!user.MustChangePassword)
                return RedirectToAction("Index", "Dashboard");

            model.Email = user.Email;

            if (!ModelState.IsValid)
            {
                _logger.LogInformation("PRIMEIRO-ACESSO POST: ModelState invalido: {Erros}",
                    string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return View(model);
            }

            if (model.NovaSenha != model.ConfirmarNovaSenha)
            {
                _logger.LogInformation("PRIMEIRO-ACESSO POST: confirmacao nao confere.");
                ModelState.AddModelError("ConfirmarNovaSenha", "A confirmação não confere com a nova senha.");
                return View(model);
            }

            var result = await _userManager.ChangePasswordAsync(user, model.SenhaAtual, model.NovaSenha);
            _logger.LogInformation("PRIMEIRO-ACESSO POST: ChangePassword Succeeded={Ok} Erros={Erros}",
                result.Succeeded,
                string.Join(" | ", result.Errors.Select(e => e.Description)));

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);
            await _signInManager.SignInAsync(user, isPersistent: false);

            TempData["Success"] = "Senha alterada com sucesso!";
            return RedirectToAction("Index", "Dashboard");
        }
    }
}

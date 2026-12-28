using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using MCR.API.Entities;

namespace MCR.API.Filters
{
    /// <summary>
    /// Primeiro acesso: usuário autenticado com MustChangePassword é forçado
    /// para a tela de troca de senha (confirmando a atual) em qualquer página MVC.
    /// Controllers [ApiController] ficam de fora (retorno 403 próprio no AuthController).
    /// </summary>
    public class MustChangePasswordFilter : IAsyncAuthorizationFilter
    {
        private readonly UserManager<UsuarioEntity> _userManager;

        public MustChangePasswordFilter(UserManager<UsuarioEntity> userManager)
        {
            _userManager = userManager;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user?.Identity?.IsAuthenticated != true)
                return;

            if (context.ActionDescriptor is ControllerActionDescriptor descriptor)
            {
                if (descriptor.ControllerTypeInfo.GetCustomAttributes(typeof(ApiControllerAttribute), true).Any())
                    return;

                if (descriptor.ControllerName.Equals("PrimeiroAcesso", StringComparison.OrdinalIgnoreCase) ||
                    descriptor.ControllerName.Equals("Login", StringComparison.OrdinalIgnoreCase))
                    return;
            }

            var idStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(idStr, out var userId))
                return;

            var entity = await _userManager.FindByIdAsync(userId.ToString());
            if (entity != null && entity.MustChangePassword)
                context.Result = new RedirectToActionResult("Index", "PrimeiroAcesso", null);
        }
    }
}

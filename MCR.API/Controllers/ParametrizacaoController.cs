using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCR.API.Models.ViewModels;

namespace MCR.API.Controllers
{
    [Authorize]
    public class ParametrizacaoController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View(new ParametrizacaoModel());
        }
    }
}

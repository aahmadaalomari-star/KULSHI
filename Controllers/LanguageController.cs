using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace KULSHI.Controllers
{
    public class LanguageController : Controller
    {
        public IActionResult ChangeLanguage(string culter , string return_url)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culter)),
                new CookieOptions { Expires = DateTime.UtcNow.AddYears(1) }
                );
            return LocalRedirect(return_url ?? "/");
        }
    }
}

using Microsoft.AspNetCore.Mvc;

namespace AssetLibrary.Web.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error/BadRequest")]
        public IActionResult BadRequestPage()
        {
            return View("BadRequest");
        }

        [Route("Error/NotFound")]
        public IActionResult NotFoundPage()
        {
            return View("NotFound");
        }

        [Route("Error/ServerError")]
        public IActionResult ServerError()
        {
            return View("Error");
        }
        [Route("Error/StatusCode")]
        public IActionResult StatusCodePage(int statusCode)
        {
            return statusCode switch
            {
                400 => View("BadRequest"),
                404 => View("NotFound"),
                _ => View("Error")
            };
        }
    }
}

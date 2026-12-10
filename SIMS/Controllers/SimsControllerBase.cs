using Microsoft.AspNetCore.Mvc;
using SIMS.Common;

namespace SIMS.Controllers
{
    public abstract class SimsControllerBase : Controller
    {
        /// <summary>Copies service errors into ModelState so the Razor view shows them next to the right field.</summary>
        protected void AddErrors(IEnumerable<ValidationError> errors)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(error.Field, error.Message);
            }
        }
    }
}

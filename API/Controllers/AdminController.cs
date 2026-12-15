using Hesketh.MecatolArchives.API.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("admin")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class AdminController : ControllerBase
{
    /// <summary>
    /// Lets a client check if the current user is an admin. Others receive a 401 or 403.
    /// </summary>
    [HttpGet]
    public ActionResult<bool> ConfirmAsync()
    {
        return Ok(true);
    }
}
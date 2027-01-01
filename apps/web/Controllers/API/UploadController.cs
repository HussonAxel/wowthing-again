using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Wowthing.Lib.Contexts;
using Wowthing.Lib.Models;
using Wowthing.Web.Models;
using Wowthing.Web.Services;

namespace Wowthing.Web.Controllers.API;

public class UploadController : Controller
{
    private readonly ILogger<UploadController> _logger;
    private readonly UploadService _uploadService;
    private readonly WowDbContext _context;

    public UploadController(
        ILogger<UploadController> logger,
        UploadService uploadService,
        WowDbContext context
    )
    {
        _logger = logger;
        _uploadService = uploadService;
        _context = context;
    }

    // CSRF defense: this endpoint is called by non-browser clients (addon sync tools)
    // and authenticates with a per-user API key in the JSON body. Cookie identity is
    // ignored, so a cross-site browser POST cannot authorize an upload. Browser
    // requests that do send an Origin header are also restricted to this site.
    // ValidateAntiForgeryToken is present for the MVC CSRF filter; ApiUploadAntiforgery
    // accepts this path because the API key, not the session cookie, authorizes it.
    [AllowAnonymous]
    [HttpPost("api/upload")]
    [Consumes("application/json")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload([FromBody] ApiUpload apiUpload)
    {
        string origin = Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !this.IsAllowedBrowserOrigin(origin))
        {
            _logger.LogWarning("Rejected upload from disallowed origin");
            return StatusCode((int)HttpStatusCode.Forbidden, "Invalid origin");
        }

        // TODO rate limit
        if (apiUpload?.ApiKey == null || apiUpload.LuaFile == null)
        {
            _logger.LogWarning("Invalid request format");
            return BadRequest("Invalid request format");
        }

        if (apiUpload.ApiKey.Length != ApplicationUser.ApiKeyLength * 2)
        {
            _logger.LogWarning(("Invalid API key format"));
            return BadRequest("Invalid API key format");
        }

        var user = await _context.ApplicationUser
            .Where(u => u.ApiKey == apiUpload.ApiKey)
            .FirstOrDefaultAsync();
        if (user == null)
        {
            _logger.LogWarning("Invalid API key");
            return StatusCode((int) HttpStatusCode.Forbidden, "Invalid API key");
        }

        await _uploadService.Process(user.Id, apiUpload.LuaFile);

        _logger.LogInformation("Accepted upload for user {userId}, {length} bytes",
            user.Id, apiUpload.LuaFile.Length);

        return Ok("Upload accepted");
    }
}

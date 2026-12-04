using Microsoft.AspNetCore.Mvc;

namespace SyndicSaaS.Api.Controllers;

/// <summary>Base controller exposing the tenant (ResidenceId) and user info from JWT claims.</summary>
[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected int ResidenceId =>
        int.TryParse(User.FindFirst("ResidenceId")?.Value, out var id) ? id : 0;

    protected int CurrentUserId =>
        int.TryParse(User.FindFirst("UserId")?.Value, out var id) ? id : 0;

    protected string? CurrentRole => User.FindFirst("Role")?.Value;
}


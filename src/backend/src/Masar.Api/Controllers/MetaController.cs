using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Masar.Api.Controllers;

public class MetaOptions
{
    public const string SectionName = "Meta";

    public int ContentVersion { get; set; } = 1;
    public string AlgorithmVersion { get; set; } = "2.1.0";
}

public record MetaResponse(string ContractVersion, int ContentVersion, string AlgorithmVersion, bool DemoMode);

/// <summary>Version handshake and demo status (contract §3, F-09).</summary>
[ApiController]
[Route("api/meta")]
[AllowAnonymous]
public class MetaController : ControllerBase
{
    /// <summary>The API contract this build implements (docs/07-api-contract.md).</summary>
    public const string ContractVersion = "2.1.0";

    private readonly MetaOptions _options;
    private readonly IConfiguration _configuration;

    public MetaController(IOptions<MetaOptions> options, IConfiguration configuration)
    {
        _options = options.Value;
        _configuration = configuration;
    }

    [HttpGet]
    [ProducesResponseType<MetaResponse>(StatusCodes.Status200OK)]
    public ActionResult<MetaResponse> Get() => new MetaResponse(
        ContractVersion,
        _options.ContentVersion,
        _options.AlgorithmVersion,
        // Glossary: demo mode is switched on with MASAR_DEMO_MODE=true.
        _configuration.GetValue<bool>("MASAR_DEMO_MODE"));
}

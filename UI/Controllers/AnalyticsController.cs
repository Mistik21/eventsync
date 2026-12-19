using System.Security.Cryptography;
using System.Text;
using eventsynс.Application.Services.Analytics;
using eventsynс.Domain.Entities;
using eventsynс.UI.Auth.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eventsynс.UI.Controllers;

[ApiController]
[Route("api/analytics")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AnalyticsController(AnalyticsService analytics, IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<AnalyticsReport>> Report(DateOnly? from, DateOnly? to, CancellationToken token)
    {
        if (from > to || from?.Year < 2000 || to?.Year > 2100)
            return BadRequest();
        return Ok(await analytics.GetReportAsync(from, to, token));
    }

    [Authorize]
    [HttpPost("invitations/{eventId:guid}")]
    public async Task<IActionResult> RecordInvitation(Guid eventId, CancellationToken token)
    {
        await analytics.RecordInvitationAsync(eventId, User.GetCurrentUserId(), token);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("surveys")]
    public async Task<IActionResult> SaveSurvey(SurveyRequest request, CancellationToken token)
    {
        var editorKey = configuration["Analytics:EditorKey"];
        if (string.IsNullOrWhiteSpace(editorKey))
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        if (Request.Headers["X-Analytics-Editor-Key"] is not [string providedKey] ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(editorKey), Encoding.UTF8.GetBytes(providedKey)))
            return StatusCode(StatusCodes.Status403Forbidden);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var valid = request.Metric switch
        {
            "timeSaved" => request.EventId is null && request.BeforeMinutes is > 0 and <= 525600 &&
                request.Value is >= 0 and <= 525600,
            "workloadReduced" => request.EventId is null && request.BeforeMinutes is null && request.Value is >= 0 and <= 100,
            "beforeBooking" => request.EventId.HasValue && request.BeforeMinutes is null && request.Value is 0 or 1,
            _ => false
        };
        if (!valid || request.Id == Guid.Empty || request.Date.Year < 2000 || request.Date > today)
            return BadRequest();

        var survey = new MetricSurvey
        {
            Id = request.Id,
            Metric = request.Metric switch
            {
                "timeSaved" => SurveyMetric.TimeSaved,
                "workloadReduced" => SurveyMetric.WorkloadReduced,
                _ => SurveyMetric.BeforeBooking
            },
            Date = request.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Value = request.Value!.Value,
            BeforeMinutes = request.BeforeMinutes,
            EventId = request.EventId
        };
        return await analytics.SaveSurveyAsync(survey, token) ? NoContent() : NotFound();
    }

    public sealed record SurveyRequest(Guid Id, string Metric, DateOnly Date, int? Value, int? BeforeMinutes, Guid? EventId);
}

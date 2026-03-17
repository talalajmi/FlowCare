using FlowCare.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseController : ControllerBase
{
    protected IActionResult OkResponse<T>(T data, string? message = null)
    {
        var response = ApiResponse<T>.Ok(data, message);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return Ok(response);
    }

    protected IActionResult CreatedResponse<T>(T data, string? message = null)
    {
        var response = ApiResponse<T>.Ok(data, message);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return StatusCode(StatusCodes.Status201Created, response);
    }

    protected IActionResult PagedResponse<T>(List<T> results, int total, int page, int size)
    {
        var pagedResult = new PagedResult<T>
        {
            Results = results,
            Total = total,
            Page = page,
            Size = size,
        };
        var response = ApiResponse<PagedResult<T>>.Ok(pagedResult);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return Ok(response);
    }

    protected IActionResult NoContentResponse()
    {
        return NoContent();
    }

    protected IActionResult BadRequestResponse(
        List<FieldError> errors,
        string message = "Validation failed"
    )
    {
        var response = ApiResponse.Error(message, errors);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return BadRequest(response);
    }

    protected IActionResult NotFoundResponse(string message)
    {
        var response = ApiResponse.Error(message);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return NotFound(response);
    }

    protected IActionResult ForbiddenResponse(string message)
    {
        var response = ApiResponse.Error(message);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return StatusCode(StatusCodes.Status403Forbidden, response);
    }

    protected IActionResult ConflictResponse(string message)
    {
        var response = ApiResponse.Error(message);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return Conflict(response);
    }

    protected IActionResult TooManyRequestsResponse(string message)
    {
        var response = ApiResponse.Error(message);
        response.TraceId = HttpContext.TraceIdentifier;
        response.Timestamp = DateTimeOffset.UtcNow;
        return StatusCode(StatusCodes.Status429TooManyRequests, response);
    }
}

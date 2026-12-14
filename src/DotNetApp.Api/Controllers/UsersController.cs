using DotNetApp.Api.Contracts;
using DotNetApp.Application.Models;
using DotNetApp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotNetApp.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/users")]
public sealed class UsersController(UserManagementService users) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await users.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.GetAsync(id, cancellationToken);
        return user is null
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "User not found." })
            : Ok(user);
    }

    [HttpPost]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.CreateAsync(
            new CreateUserCommand(request.Email, request.DisplayName, request.Password, request.IsAdmin),
            cancellationToken);
        return user is null
            ? Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Unable to create user." })
            : CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.UpdateAsync(
            id,
            new UpdateUserCommand(request.Email, request.DisplayName, request.IsAdmin),
            request.Password,
            cancellationToken);
        if (user.Failure == UserUpdateFailure.NotFound)
        {
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "User not found." });
        }
        if (user.User is null)
        {
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Email unavailable." });
        }
        return Ok(user.User);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        if (!await users.DeactivateAsync(id, cancellationToken))
        {
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "User not found." });
        }
        return NoContent();
    }
}

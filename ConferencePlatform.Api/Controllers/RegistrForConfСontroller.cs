using System.IdentityModel.Tokens.Jwt;
using ConferencePlatform.Api.Auth;
using ConferencePlatform.Api.Data;
using ConferencePlatform.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConferencePlatform.Api.Controllers;

[ApiController]
[Route("api/registrations")]
public class RegistrationsController : ControllerBase
{
    private readonly AppDbContext _context;

    public RegistrationsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<Registration>>> GetAll([FromQuery] string? conferenceId)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (userId is null) return Unauthorized();

        var query = _context.Registrations.AsQueryable();

        if (!User.IsInRole(OrganizerAccount.Role))
        {
            query = query.Where(r => r.UserId == userId);
        }

        if (!string.IsNullOrEmpty(conferenceId))
        {
            query = query.Where(r => r.ConferenceId == conferenceId);
        }

        var registrations = await query.ToListAsync();
        return Ok(registrations);
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Registration>> Create([FromBody] CreateRegistrationDto dto)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (userId is null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(dto.ConferenceId))
            return BadRequest(new { message = "Укажи ID конференции." });

        var conferenceExists = await _context.Conferences.AnyAsync(c => c.Id == dto.ConferenceId);
        if (!conferenceExists)
            return NotFound(new { message = "Конференция не найдена." });

        var alreadyRegistered = await _context.Registrations
            .AnyAsync(r => r.ConferenceId == dto.ConferenceId && r.UserId == userId);
        if (alreadyRegistered)
            return Conflict(new { message = "Вы уже зарегистрированы на эту конференцию." });

        var registration = new Registration
        {
            Id = Guid.NewGuid().ToString(),
            ConferenceId = dto.ConferenceId,
            UserId = userId,
            RegisteredAt = DateTime.UtcNow,
            Status = "Confirmed"
        };

        _context.Registrations.Add(registration);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = registration.Id }, registration);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> Delete(string id)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (userId is null) return Unauthorized();

        var registration = await _context.Registrations.FindAsync(id);
        if (registration is null)
            return NotFound(new { message = "Регистрация не найдена." });

        if (registration.UserId != userId && !User.IsInRole(OrganizerAccount.Role))
            return Forbid();

        _context.Registrations.Remove(registration);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class CreateRegistrationDto
{
    public string ConferenceId { get; set; } = string.Empty;
}
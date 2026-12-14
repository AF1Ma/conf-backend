using ConferencePlatform.Api.Auth;
using ConferencePlatform.Api.Data;
using ConferencePlatform.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConferencePlatform.Api.Controllers;

[ApiController]
[Route("api/partners")]
public class PartnersController : ControllerBase
{
    private readonly AppDbContext _context;

    public PartnersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Partner>>> GetAll([FromQuery] string? conferenceId)
    {
        var query = _context.Partners.AsQueryable();

        if (!string.IsNullOrEmpty(conferenceId))
        {
            query = query.Where(p => p.ConferenceId == conferenceId);
        }

        var partners = await query.ToListAsync();
        return Ok(partners);
    }

    [HttpPost]
    [Authorize(Roles = OrganizerAccount.Role)]
    public async Task<ActionResult<Partner>> Create([FromBody] CreatePartnerDto dto)
    {
        var companyName = dto.CompanyName.Trim();
        var tier = string.IsNullOrWhiteSpace(dto.Tier) ? "General" : dto.Tier.Trim();
        var logoUrl = dto.LogoUrl.Trim();

        if (string.IsNullOrWhiteSpace(dto.ConferenceId))
            return BadRequest(new { message = "Укажи ID конференции." });

        if (companyName.Length is < 1 or > 120)
            return BadRequest(new { message = "Название компании должно быть от 1 до 120 символов." });

        if (tier.Length > 50 || logoUrl.Length > 500)
            return BadRequest(new { message = "Слишком длинный уровень партнёрства или ссылка на логотип." });

        var conferenceExists = await _context.Conferences.AnyAsync(c => c.Id == dto.ConferenceId);
        if (!conferenceExists)
            return NotFound(new { message = "Конференция не найдена." });

        var partner = new Partner
        {
            Id = Guid.NewGuid().ToString(),
            ConferenceId = dto.ConferenceId,
            CompanyName = companyName,
            Tier = tier,
            LogoUrl = logoUrl
        };

        _context.Partners.Add(partner);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = partner.Id }, partner);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = OrganizerAccount.Role)]
    public async Task<IActionResult> Delete(string id)
    {
        var partner = await _context.Partners.FindAsync(id);
        if (partner is null)
            return NotFound(new { message = "Партнёр не найден." });

        _context.Partners.Remove(partner);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class CreatePartnerDto
{
    public string ConferenceId { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Tier { get; set; } = "General";
    public string LogoUrl { get; set; } = string.Empty;
}
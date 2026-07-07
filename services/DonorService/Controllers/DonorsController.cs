using DonorService.Models.DTO;
using DonorService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DonorService.Controllers;

[ApiController]
[Authorize(Roles = "manager")]
[Route("api/[controller]")]
public class DonorsController : ControllerBase
{
    private readonly IDonorService _donorService;
    private readonly ILogger<DonorsController> _logger;

    public DonorsController(IDonorService donorService, ILogger<DonorsController> logger)
    {
        _donorService = donorService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var donors = await _donorService.GetAllAsync();
        return Ok(donors);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var donor = await _donorService.GetByIdAsync(id);
        return donor == null ? NotFound() : Ok(donor);
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] DonorDTO donorDTO)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var id = await _donorService.CreateAsync(donorDTO);
            return CreatedAtAction(nameof(Get), new { id }, donorDTO);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Conflict adding donor with email {Email}", donorDTO.Email);
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(int id, [FromBody] DonorDTO donorDTO)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var updated = await _donorService.UpdateAsync(id, donorDTO);
            return updated ? Ok(donorDTO) : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Conflict updating donor {Id}", id);
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var removed = await _donorService.DeleteAsync(id);
        return removed ? NoContent() : NotFound();
    }

    [HttpGet("filter/name")]
    public async Task<IActionResult> FilterByName([FromQuery] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "שם לסינון נדרש" });

        return Ok(await _donorService.FilterByNameAsync(name));
    }

    [HttpGet("filter/email")]
    public async Task<IActionResult> FilterByEmail([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { message = "אימייל לסינון נדרש" });

        return Ok(await _donorService.FilterByEmailAsync(email));
    }

    [HttpGet("filter/gift")]
    public async Task<IActionResult> FilterByGiftName([FromQuery] string giftName)
    {
        if (string.IsNullOrWhiteSpace(giftName))
            return BadRequest(new { message = "שם מתנה לסינון נדרש" });

        return Ok(await _donorService.FilterByGiftNameAsync(giftName));
    }
}

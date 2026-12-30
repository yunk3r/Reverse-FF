using Microsoft.AspNetCore.Mvc;
using Reverse_FF;
using System.Collections.Generic;
using System.Threading.Tasks;


[ApiController]
[Route("[controller]")]
public class RankingController : ControllerBase
{
    private readonly IRankingContext _context;

    public RankingController(IRankingContext context)
    {
        _context = context;
    }

    [HttpPost("rank")]
    public async Task<ActionResult<double>> Rank([FromBody] RankRequest request)
    {
        if (request == null || request.Response == null)
        {
            return BadRequest();
        }

        if (request.Response.Length > 150)
        {
            return BadRequest("Response is too long");
        }

        var ranked = await _context.GetRankedResponsesAsync(request.QuestionNumber, request.Response);
        if (ranked == null)
        {
            return NotFound();
        }

        return Ok(ranked);
    }
}


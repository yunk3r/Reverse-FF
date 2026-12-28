using Microsoft.AspNetCore.Mvc;
using Reverse_FF;
using System.Collections.Generic;
using System.Threading.Tasks;


[ApiController]
[Route("[controller]")]
public class RankingController : ControllerBase
{
    private readonly IRankingRepository _repository;

    public RankingController(IRankingRepository repository)
    {
        _repository = repository;
    }

    [HttpPost("rank")]
    public async Task<ActionResult<double>> Rank([FromBody] RankRequest request)
    {
        if (request == null || request.Response == null)
        {
            return BadRequest();
        }

        // Longest question on db is 127.
        if (request.Question.Length > 130)
        {
            return BadRequest("Question is too long");
        }

        if (request.Response.Length > 150)
        {
            return BadRequest("Response is too long");
        }

        var ranked = await _repository.GetRankedResponsesAsync(request.Response, request.Question);
        return Ok(ranked);
    }
}


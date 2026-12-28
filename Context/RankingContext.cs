using System;

public class RankingContext : IRankingContext
{
    private readonly IRankingRepository _rankingRepo;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public RankingContext(IRankingRepository rankingRepo)
    {
        _rankingRepo = rankingRepo;
    }
    public async Task<double> GetRankedResponsesAsync(string response, string question)
    {
        // Limit to 1 request hitting the llm at a time. 
        await _semaphore.WaitAsync();
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var score = await _rankingRepo.GetRankedResponsesAsync(response, question, cts.Token);
            return score;

        }
        finally
        {
            _semaphore.Release();
        }
    }
}

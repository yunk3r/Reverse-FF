using System;

public class RankingContext : IRankingContext
{
    private readonly IRankingRepository _rankingRepo;
    private readonly IQuestionAnswerRepository _questionAnswerRepo;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public RankingContext(IRankingRepository rankingRepo, IQuestionAnswerRepository questionAnswerRepo)
    {
        _rankingRepo = rankingRepo;
        _questionAnswerRepo = questionAnswerRepo;
    }
    public async Task<double?> GetRankedResponsesAsync(long questionNumber, string response)
    {
        var questionAnswer = await _questionAnswerRepo.GetQuestionAnswerById((int)questionNumber);
        if (questionAnswer == null)
        {
            return null;
        }

        // Limit to 1 request hitting the llm at a time. 
        await _semaphore.WaitAsync();
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var score = await _rankingRepo.GetRankedResponsesAsync(response, questionAnswer.Question, cts.Token);
            return score;

        }
        finally
        {
            _semaphore.Release();
        }
    }
}

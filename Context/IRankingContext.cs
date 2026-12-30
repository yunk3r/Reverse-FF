using System.Threading;

public interface IRankingContext
{
    public Task<double?> GetRankedResponsesAsync(long questionNumber, string response);
}

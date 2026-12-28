using System.Threading;

public interface IRankingContext
{
    public Task<double> GetRankedResponsesAsync(string response, string question);
}

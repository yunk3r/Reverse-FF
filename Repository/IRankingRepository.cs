
using System.Threading;

public interface IRankingRepository
{
    Task<double> GetRankedResponsesAsync(string response, string question, CancellationToken cancellationToken = default);
}
